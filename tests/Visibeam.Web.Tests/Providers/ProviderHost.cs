using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.DependencyInjection;
using Visibeam.Testing;
using Visibeam.Web.Providers;

namespace Visibeam.Web.Tests.Providers;

internal static class ProviderHost
{
    public static WebHost Create(TestDatabase database, FakeProvider provider, bool createsPeople = false) => new(
        database,
        new()
        {
            [$"{ProviderOptions.Section}:Name"] = "Example login",
            [$"{ProviderOptions.Section}:Issuer"] = FakeProvider.Issuer,
            [$"{ProviderOptions.Section}:ClientId"] = FakeProvider.Client,
            [$"{ProviderOptions.Section}:ClientSecret"] = FakeProvider.Secret,
            [$"{ProviderOptions.Section}:Domains:0"] = "example.test",
            [$"{ProviderOptions.Section}:CreatesPeople"] = $"{createsPeople}",
        },
        services => services.Configure<OpenIdConnectOptions>(ProviderOptions.Scheme, options => options.BackchannelHttpHandler = provider));
}
