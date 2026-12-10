using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Nop.Core.Infrastructure;
using Nop.Plugin.Misc.Korgun.Services;

namespace Nop.Plugin.Misc.Korgun.Infrastructure;

public class NopStartup : INopStartup
{
    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        // Login credentials are query parameters in this API contract. Suppress the default
        // HttpClient request logging so the password is not written into application logs.
        services.AddHttpClient<KorgunApiClient>(client => client.Timeout = TimeSpan.FromSeconds(60)).RemoveAllLoggers();
        services.AddHttpClient<KorgunProductImportService>(client => client.Timeout = TimeSpan.FromSeconds(30)).RemoveAllLoggers();
        services.AddSingleton<KorgunProductImportJobQueue>();
        services.AddHostedService(provider => provider.GetRequiredService<KorgunProductImportJobQueue>());
    }

    public void Configure(IApplicationBuilder application) { }
    public int Order => 3000;
}
