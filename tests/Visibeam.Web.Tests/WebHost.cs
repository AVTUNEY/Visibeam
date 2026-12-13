using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Visibeam.Storage;
using Visibeam.Testing;

namespace Visibeam.Web.Tests;

internal sealed class WebHost(TestDatabase database, Dictionary<string, string>? settings = null, Action<IServiceCollection>? services = null)
    : WebApplicationFactory<Resources.Text>
{
    public HttpClient CreateVisitor(string? token = null)
    {
        var client = CreateClient(new() { AllowAutoRedirect = false, HandleCookies = false });
        if (token is not null)
        {
            client.DefaultRequestHeaders.Add("Cookie", $"session={token}");
        }

        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Icons:Enabled", "false");
        builder.UseSetting("Signals:Enabled", "false");
        builder.ConfigureTestServices(services ?? (static _ => { }));
        foreach (var (key, value) in settings ?? [])
        {
            builder.UseSetting(key, value);
        }

        builder.UseSetting($"{DatabaseOptions.Section}:{nameof(DatabaseOptions.OwnerConnection)}", database.Options.OwnerConnection);
        builder.UseSetting($"{DatabaseOptions.Section}:{nameof(DatabaseOptions.WebConnection)}", database.Options.WebConnection);
        builder.UseSetting($"{DatabaseOptions.Section}:{nameof(DatabaseOptions.CollectorConnection)}", database.Options.CollectorConnection);
    }
}
