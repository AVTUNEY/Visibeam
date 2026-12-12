using Visibeam.Domain.Events;
using Visibeam.Domain.Text;
using Visibeam.Ingestion.Events;
using Visibeam.Ingestion.Payloads;

namespace Visibeam.Ingestion.Enrichment;

internal sealed class PageReader(bool removeTrailingSlash)
{
    private const string PlaceholderHost = "localhost";

    private static readonly PageDetails _empty = new() { Path = "/" };

    public PayloadProblem? Read(EventPayload payload, out PageDetails page)
    {
        page = _empty;
        var host = PageAddress.NormalizeHost(payload.Host);
        if (host is null && !string.IsNullOrEmpty(payload.Host))
        {
            return PayloadProblem.InvalidHost;
        }

        if (!PageAddress.TryParse(payload.Url, host ?? PlaceholderHost, out var address))
        {
            return PayloadProblem.InvalidUrl;
        }

        var siteHost = host ?? address.Hostname;
        var campaign = CampaignReader.Read(address.Query);
        var query = SafeText.Clean(address.Query, FieldLengths.Url);
        var referrer = ReadReferrer(payload.Referrer, siteHost);
        var referrerDomain = referrer is null ? null : ExternalDomain(referrer, siteHost);
        page = new()
        {
            Path = SafeText.Clean(ReadPath(address), FieldLengths.Url) ?? "/",
            Query = query,
            Hostname = SafeText.Clean(siteHost, FieldLengths.Hostname),
            Title = SafeText.Clean(payload.Title, FieldLengths.Title),
            ReferrerDomain = referrerDomain,
            ReferrerPath = referrer is null ? null : SafeText.Clean(PercentDecoder.DecodePath(referrer.Path), FieldLengths.Url),
            ReferrerQuery = SafeText.Clean(referrer?.Query, FieldLengths.Url),
            Campaign = campaign,
            Channel = ChannelClassifier.Classify(query, referrerDomain, campaign.Source, campaign.Medium),
        };
        return null;
    }

    private string ReadPath(PageAddress address)
    {
        var path = address.Path;
        if (removeTrailingSlash && path.Length > 1 && path[^1] == '/')
        {
            path = path[..^1];
        }

        return PercentDecoder.DecodePath(path + address.Fragment);
    }

    private static PageAddress? ReadReferrer(string? referrer, string siteHost) =>
        !string.IsNullOrEmpty(referrer) && PageAddress.TryParse(referrer, siteHost, out var address) ? address : null;

    private static string? ExternalDomain(PageAddress referrer, string siteHost)
    {
        var domain = PageAddress.WithoutWww(referrer.Hostname);
        return domain.Equals(PageAddress.WithoutWww(siteHost), StringComparison.OrdinalIgnoreCase)
            ? null
            : SafeText.Clean(domain, FieldLengths.Url);
    }
}
