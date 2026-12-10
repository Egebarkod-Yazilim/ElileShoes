using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Nop.Core.Infrastructure;
using Nop.Plugin.Misc.TrendyolImport.Services;

namespace Nop.Plugin.Misc.TrendyolImport.Infrastructure;

public class NopStartup : INopStartup
{
    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        // Requests carry the Basic auth header; keep HttpClient request logging off so it never reaches logs.
        // Per-request timeouts come from plugin settings, so the client-level timeout is only an upper bound.
        services.AddHttpClient<TrendyolApiClient>(client => client.Timeout = TimeSpan.FromMinutes(5)).RemoveAllLoggers();
        services.AddScoped<TrendyolProductImportService>();
        services.AddSingleton<TrendyolProductImportJobQueue>();
        services.AddHostedService(provider => provider.GetRequiredService<TrendyolProductImportJobQueue>());
    }

    public void Configure(IApplicationBuilder application) { }
    public int Order => 3000;
}
