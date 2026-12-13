namespace Visibeam.Domain.Sites;

public sealed record LinkDestination(string Url, string Host)
{
    public const int LongestLength = 2000;

    public static LinkDestination? Parse(string? input)
    {
        var text = input?.Trim() ?? "";
        if (text.Length == 0 || text.Any(char.IsControl))
        {
            return null;
        }

        var absolute = text.Contains("://", StringComparison.Ordinal) ? text : $"https://{text}";
        if (!Uri.TryCreate(absolute, UriKind.Absolute, out var uri)
            || uri.Scheme is not ("http" or "https") || uri.UserInfo.Length > 0 || uri.IdnHost.Length == 0)
        {
            return null;
        }

        var url = new UriBuilder(uri) { Host = uri.IdnHost }.Uri.AbsoluteUri;
        return url.Length <= LongestLength && url.All(char.IsAscii) ? new(url, uri.IdnHost.ToLowerInvariant()) : null;
    }
}
