using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Visibeam.Storage;

namespace Visibeam.Collector.Tests;

internal sealed class CollectorHost(string collectorConnection, string spoolDirectory, bool acceptServerSideFields = true)
    : WebApplicationFactory<Collecting.EventCollector>
{
    public const string BrowserAgent =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36";

    public HttpClient CreateBrowser()
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add("User-Agent", BrowserAgent);
        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting($"{DatabaseOptions.Section}:{nameof(DatabaseOptions.CollectorConnection)}", collectorConnection);
        builder.UseSetting("Collection:Secret", new string('s', 32));
        builder.UseSetting("Collection:SpoolDirectory", spoolDirectory);
        builder.UseSetting("Collection:AcceptServerSideFields", acceptServerSideFields.ToString());
    }
}
