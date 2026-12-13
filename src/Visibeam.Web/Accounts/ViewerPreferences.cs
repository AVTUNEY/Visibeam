using Visibeam.Domain.Reporting;

namespace Visibeam.Web.Accounts;

public sealed record ViewerPreferences(string Theme, string TimeZoneId)
{
    public const string ThemeCookie = "theme";
    public const string TimeZoneCookie = "zone";
    public const string SystemTheme = "system";

    public static IReadOnlyList<string> Themes { get; } = [SystemTheme, "light", "dark"];

    public static ViewerPreferences Read(HttpContext? context)
    {
        var theme = context?.User.Theme() ?? context?.Request.Cookies[ThemeCookie];
        var zone = context?.User.TimeZoneId() ?? context?.Request.Cookies[TimeZoneCookie];
        return new(
            theme is not null && Themes.Contains(theme) ? theme : SystemTheme,
            TimeZoneNames.Find(zone)?.Id ?? TimeZoneInfo.Utc.Id);
    }
}
