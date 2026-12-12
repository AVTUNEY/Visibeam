using System.Diagnostics.CodeAnalysis;

namespace Visibeam.Ingestion.Enrichment;

internal sealed record PageAddress(string Hostname, string Path, string Query, string Fragment)
{
    private const string Scheme = "https://";
    private const string WwwPrefix = "www.";

    public static bool TryParse(string? url, string fallbackHost, [NotNullWhen(true)] out PageAddress? address)
    {
        address = null;
        var isRelative = string.IsNullOrEmpty(url) || IsRelative(url);
        var absolute = isRelative ? $"{Scheme}{fallbackHost}{(url is ['/', ..] ? "" : "/")}{url}" : url!;
        if (!Uri.TryCreate(absolute, UriKind.Absolute, out var uri))
        {
            return false;
        }

        address = new(uri.IdnHost.ToLowerInvariant(), uri.AbsolutePath, uri.Query.TrimStart('?'), uri.Fragment);
        return true;
    }

    public static string WithoutWww(string hostname) =>
        hostname.StartsWith(WwwPrefix, StringComparison.OrdinalIgnoreCase) ? hostname[WwwPrefix.Length..] : hostname;

    public static string? NormalizeHost(string? host) =>
        string.IsNullOrWhiteSpace(host) || host.AsSpan().ContainsAny("/?#@ ")
            ? null
            : Uri.TryCreate($"{Scheme}{host}", UriKind.Absolute, out var uri) && uri.IdnHost.Length > 0 ? uri.IdnHost.ToLowerInvariant() : null;

    private static bool IsRelative(string url) =>
        url[0] is '/' or '?' or '#' ? !url.StartsWith("//", StringComparison.Ordinal) : !url.Contains("://", StringComparison.Ordinal);
}
