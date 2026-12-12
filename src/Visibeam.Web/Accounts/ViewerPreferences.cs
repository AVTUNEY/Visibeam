namespace Visibeam.Web.Accounts;

public sealed record ViewerPreferences(string Theme, string TimeZoneId)
{
    public const string ThemeCookie = "theme";
    public const string TimeZoneCookie = "zone";
    public const string SystemTheme = "system";

    public static IReadOnlyList<string> Themes { get; } = [SystemTheme, "light", "dark"];

    public static ViewerPreferences Read(HttpContext? context)
    {
        var theme = context?.Request.Cookies[ThemeCookie];
        var zone = context?.User.TimeZoneId() ?? context?.Request.Cookies[TimeZoneCookie];
        return new(
            theme is not null && Themes.Contains(theme) ? theme : SystemTheme,
            zone is not null && TimeZoneInfo.TryFindSystemTimeZoneById(zone, out var known) && known.HasIanaId ? known.Id : TimeZoneInfo.Utc.Id);
    }
}
