using DnsClient;
using Visibeam.Storage.Branding;

namespace Visibeam.Web.Brands;

internal static class BrandRegistration
{
    public static void AddBrands(this IServiceCollection services)
    {
        services.AddSingleton<IDnsQuery>(static _ => new LookupClient(new LookupClientOptions { Timeout = TimeSpan.FromSeconds(4), Retries = 1, UseCache = false }));
        services.AddSingleton<IDomainRecords, DnsDomainRecords>();
        services.AddSingleton<BrandedMail>();
    }
}
