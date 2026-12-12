namespace Visibeam.Web;

public static class Paths
{
    public const string Home = "/";
    public const string Setup = "/setup";
    public const string SignIn = "/sign-in";
    public const string SignOut = "/sign-out";
    public const string Appearance = "/appearance";
    public const string Language = "/language";
    public const string ReturnParameter = "to";

    public static string Workspace(string slug) => $"/w/{slug}";

    public static string NewSite(string slug) => $"/w/{slug}/new-site";

    public static string Overview(string slug, Guid siteId) => $"/w/{slug}/{siteId}";

    public static string Settings(string slug, Guid siteId) => $"{Overview(slug, siteId)}/settings";

    public static string Audiences(string slug, Guid siteId) => $"{Overview(slug, siteId)}/audiences";

    public static string Icon(string slug, Guid siteId) => $"{Overview(slug, siteId)}/icon";

    public static string Session(string slug, Guid siteId, Guid sessionId) => $"/w/{slug}/{siteId}/sessions/{sessionId}";

    public static string SessionProperties(string slug, Guid siteId) => $"/w/{slug}/{siteId}/sessions/properties";

    public static string Local(string? target) =>
        target is ['/', ..] && target is not ['/', '/' or '\\', ..] && !target.Any(char.IsControl) ? target : Home;
}
