using Visibeam.Ingestion.Enrichment;

namespace Visibeam.Collector.Collecting;

internal static class EdgePlaces
{
    private const int CountryLength = 2;

    private static readonly (string Country, string Region, string City)[] _networks =
    [
        ("CF-IPCountry", "CF-Region-Code", "CF-IPCity"),
        ("X-Vercel-IP-Country", "X-Vercel-IP-Country-Region", "X-Vercel-IP-City"),
        ("CloudFront-Viewer-Country", "CloudFront-Viewer-Country-Region", "CloudFront-Viewer-City"),
    ];

    private static readonly string[] _notCountries = ["XX", "T1"];

    public static Place? Read(IHeaderDictionary headers)
    {
        foreach (var (countryHeader, regionHeader, cityHeader) in _networks)
        {
            if (headers[countryHeader].ToString() is { Length: CountryLength } country && !_notCountries.Contains(country))
            {
                var code = country.ToUpperInvariant();
                var region = headers[regionHeader].ToString();
                return new(code, region.Length == 0 ? null : $"{code}-{region}", City(headers[cityHeader]));
            }
        }

        return null;
    }

    private static string? City(string? value) => string.IsNullOrEmpty(value) ? null : Uri.UnescapeDataString(value);
}
