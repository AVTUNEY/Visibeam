using System.Buffers;

namespace Visibeam.Domain.Sharing;

public static class FrameOrigin
{
    public const int Most = 20;

    private const string SchemeSeparator = "://";

    private static readonly SearchValues<char> _hostCharacters = SearchValues.Create("abcdefghijklmnopqrstuvwxyz0123456789-.");

    public static string? Normalize(string? input)
    {
        var text = input?.Trim() ?? "";
        var address = text.Contains(SchemeSeparator, StringComparison.Ordinal) ? text : $"{Uri.UriSchemeHttps}{SchemeSeparator}{text}";
        if (!Uri.TryCreate(address, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)
            || uri.UserInfo.Length > 0
            || uri.PathAndQuery != "/"
            || uri.Fragment.Length > 0)
        {
            return null;
        }

        var host = uri.IdnHost.ToLowerInvariant();
        return host.Length == 0 || host.AsSpan().ContainsAnyExcept(_hostCharacters)
            ? null
            : uri.IsDefaultPort ? $"{uri.Scheme}{SchemeSeparator}{host}" : $"{uri.Scheme}{SchemeSeparator}{host}:{uri.Port}";
    }
}
