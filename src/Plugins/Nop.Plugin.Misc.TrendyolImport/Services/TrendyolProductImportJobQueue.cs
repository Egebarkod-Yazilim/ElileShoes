using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Nop.Plugin.Misc.TrendyolImport.Services;

/// <summary>
/// Runs at most one Trendyol import at a time in the background so the admin request returns immediately.
/// </summary>
public sealed class TrendyolProductImportJobQueue : BackgroundService
{
    private readonly Channel<Guid> _queue = Channel.CreateBounded<Guid>(1);
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly object _sync = new();
    private TrendyolProductImportJob _current = new() { State = JobStates.Idle, Message = "Henüz Trendyol ürün aktarımı yapılmadı." };

    public TrendyolProductImportJobQueue(IServiceScopeFactory scopeFactory) => _scopeFactory = scopeFactory;

    public TrendyolProductImportJob GetCurrent()
    {
        lock (_sync)
            return _current with { Errors = _current.Errors.ToArray() };
    }

    public TrendyolProductImportJob Start()
    {
        lock (_sync)
        {
            if (_current.IsActive)
                return _current;

            _current = new TrendyolProductImportJob
            {
                Id = Guid.NewGuid(),
                State = JobStates.Queued,
                Message = "Trendyol ürünleri kuyruğa alındı.",
                StartedOnUtc = DateTime.UtcNow
            };
            _queue.Writer.TryWrite(_current.Id);
            return _current;
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var id in _queue.Reader.ReadAllAsync(stoppingToken))
        {
            lock (_sync)
            {
                if (_current.Id != id)
                    continue;
                _current = _current with { State = JobStates.Running, Message = "Trendyol ürün listesi alınıyor ve aktarılıyor." };
            }

            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                var importer = scope.ServiceProvider.GetRequiredService<TrendyolProductImportService>();
                var result = await importer.ImportAllAsync((processed, total) => UpdateProgress(id, processed, total), stoppingToken);
                Complete(id, current => current with
                {
                    State = JobStates.Completed,
                    Message = "Trendyol ürün aktarımı tamamlandı.",
                    Processed = result.Processed,
                    Total = result.Total,
                    Created = result.Created,
                    Updated = result.Updated,
                    Skipped = result.Skipped,
                    Failed = result.Failed,
                    Unpublished = result.Unpublished,
                    Errors = result.Errors.ToArray()
                });
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                Complete(id, current => current with { State = JobStates.Failed, Message = "Uygulama durduğu için aktarım tamamlanamadı." });
                throw;
            }
            catch (Exception exception)
            {
                Complete(id, current => current with { State = JobStates.Failed, Message = exception.Message });
            }
        }
    }

    private void Complete(Guid id, Func<TrendyolProductImportJob, TrendyolProductImportJob> update)
    {
        lock (_sync)
            if (_current.Id == id)
                _current = update(_current) with { FinishedOnUtc = DateTime.UtcNow };
    }

    private void UpdateProgress(Guid id, int processed, int total)
    {
        lock (_sync)
            if (_current.Id == id)
                _current = _current with { Processed = processed, Total = total };
    }
}

public static class JobStates
{
    public const string Idle = "Idle";
    public const string Queued = "Queued";
    public const string Running = "Running";
    public const string Completed = "Completed";
    public const string Failed = "Failed";
}

public sealed record TrendyolProductImportJob
{
    public Guid Id { get; init; }
    public string State { get; init; }
    public string Message { get; init; }
    public DateTime? StartedOnUtc { get; init; }
    public DateTime? FinishedOnUtc { get; init; }
    public int Processed { get; init; }
    public int Total { get; init; }
    public int Created { get; init; }
    public int Updated { get; init; }
    public int Skipped { get; init; }
    public int Failed { get; init; }
    public int Unpublished { get; init; }
    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();

    public bool IsActive => State is JobStates.Running or JobStates.Queued;
}
