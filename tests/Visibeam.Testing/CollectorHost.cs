using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Visibeam.Storage;

namespace Visibeam.Testing;

internal sealed class CollectorHost(
    string collectorConnection, string spoolDirectory, bool acceptServerSideFields = true, string? geoDatabasePath = null, int? preflightMaxAge = null)
    : WebApplicationFactory<Collector.Collecting.EventCollector>
{
    public const string BrowserAgent =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36";

    public HttpClient CreateBrowser()
    {
        var client = CreateClient(new() { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Add("User-Agent", BrowserAgent);
        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(static services => services.AddSingleton<IStartupFilter, LoopbackPeer>());
        builder.ConfigureLogging(static logging => logging.ClearProviders());
        builder.UseSetting($"{DatabaseOptions.Section}:{nameof(DatabaseOptions.CollectorConnection)}", collectorConnection);
        builder.UseSetting("Collection:Secret", new string('s', 32));
        builder.UseSetting("Collection:SpoolDirectory", spoolDirectory);
        builder.UseSetting("Collection:AcceptServerSideFields", acceptServerSideFields.ToString());
        builder.UseSetting("Collection:GeoDatabasePath", geoDatabasePath ?? "");
        if (preflightMaxAge is { } seconds)
        {
            builder.UseSetting("Collection:PreflightMaxAge", seconds.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
    }
}
