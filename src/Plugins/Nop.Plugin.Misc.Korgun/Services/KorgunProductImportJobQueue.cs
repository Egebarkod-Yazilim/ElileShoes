using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Nop.Plugin.Misc.Korgun.Services;

public sealed class KorgunProductImportJobQueue : BackgroundService
{
    private readonly Channel<Guid> _queue = Channel.CreateBounded<Guid>(1);
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly object _sync = new();
    private KorgunProductImportJob _current = new() { State = "Idle", Message = "Henüz ürün aktarımı yapılmadı." };

    public KorgunProductImportJobQueue(IServiceScopeFactory scopeFactory) => _scopeFactory = scopeFactory;

    public KorgunProductImportJob GetCurrent()
    {
        lock (_sync)
            return _current with { Errors = _current.Errors.ToArray() };
    }

    public KorgunProductImportJob Start()
    {
        lock (_sync)
        {
            if (_current.State is "Running" or "Queued")
                return _current;

            _current = new KorgunProductImportJob
            {
                Id = Guid.NewGuid(),
                State = "Queued",
                Message = "Korgün ürünleri kuyruğa alındı."
            };
            _queue.Writer.TryWrite(_current.Id);
            return _current;
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var schedulerTask = ScheduleImportsAsync(stoppingToken);
        await foreach (var id in _queue.Reader.ReadAllAsync(stoppingToken))
        {
            lock (_sync)
            {
                if (_current.Id != id)
                    continue;
                _current = _current with { State = "Running", Message = "Korgün ürünleri aktarılıyor." };
            }

            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                var importer = scope.ServiceProvider.GetRequiredService<KorgunProductImportService>();
                var result = await importer.ImportAllAsync((processed, total) => UpdateProgress(id, processed, total), stoppingToken);
                lock (_sync)
                    if (_current.Id == id)
                        _current = _current with
                        {
                            State = "Completed",
                            Message = "Ürün aktarımı tamamlandı.",
                            Processed = result.Processed,
                            Total = result.Total,
                            Created = result.Created,
                            Updated = result.Updated,
                            Skipped = result.Skipped,
                            Failed = result.Failed,
                            Errors = result.Errors.ToArray()
                        };
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                lock (_sync)
                    if (_current.Id == id)
                        _current = _current with { State = "Failed", Message = "Uygulama durduğu için ürün aktarımı tamamlanamadı." };
                throw;
            }
            catch (Exception exception)
            {
                lock (_sync)
                    if (_current.Id == id)
                        _current = _current with { State = "Failed", Message = exception.Message };
            }
        }

        await schedulerTask;
    }

    private async Task ScheduleImportsAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
            Start();
    }

    private void UpdateProgress(Guid id, int processed, int total)
    {
        lock (_sync)
            if (_current.Id == id)
                _current = _current with { Processed = processed, Total = total };
    }
}

public sealed record KorgunProductImportJob
{
    public Guid Id { get; init; }
    public string State { get; init; }
    public string Message { get; init; }
    public int Processed { get; init; }
    public int Total { get; init; }
    public int Created { get; init; }
    public int Updated { get; init; }
    public int Skipped { get; init; }
    public int Failed { get; init; }
    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();
}
