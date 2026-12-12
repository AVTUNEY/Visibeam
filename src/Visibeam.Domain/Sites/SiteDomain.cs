namespace Visibeam.Domain.Sites;

public static class SiteDomain
{
    private const int MaxLength = 253;

    public static string? Normalize(string? input)
    {
        var text = input?.Trim() ?? "";
        if (text.Length == 0)
        {
            return null;
        }

        var absolute = text.Contains("://", StringComparison.Ordinal) ? text : $"https://{text}";
        if (!Uri.TryCreate(absolute, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https") || uri.UserInfo.Length > 0)
        {
            return null;
        }

        var host = uri.IdnHost.ToLowerInvariant();
        var isPublicName = host.Contains('.', StringComparison.Ordinal) || host == "localhost";
        return isPublicName && host.Length <= MaxLength ? host : null;
    }
}
