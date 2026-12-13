using Visibeam.Domain.Sites;

namespace Visibeam.Domain.Branding;

public static class BrandDomain
{
    private const string RecordPrefix = "_verify.";
    private const string ValuePrefix = "verification=";

    public static string? Normalize(string? text) =>
        SiteDomain.Normalize(text ?? "") is { } host && host.Contains('.', StringComparison.Ordinal) && !host.Contains(':', StringComparison.Ordinal)
            && !System.Net.IPAddress.TryParse(host, out _)
            ? host
            : null;

    public static string RecordName(string domain) => RecordPrefix + domain;

    public static string RecordValue(string token) => ValuePrefix + token;
}
