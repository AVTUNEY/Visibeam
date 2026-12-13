using Visibeam.Storage.Accounts;
using Visibeam.Web.Accounts;
using Visibeam.Web.Hosting;

namespace Visibeam.Web.Features.Settings;

public sealed class SettingsForm
{
    public string? Name { get; set; }

    public string? Language { get; set; }

    public string? Theme { get; set; }

    public string? TimeZone { get; set; }

    public string? FirstDay { get; set; }

    public string? Period { get; set; }

    public string? Current { get; set; }

    public string? Password { get; set; }

    public Guid? Session { get; set; }

    internal ProfileDraft Draft() => new(
        Name ?? "",
        ViewerPreferences.Themes.Contains(Theme) ? Theme! : ViewerPreferences.SystemTheme,
        Languages.All.FirstOrDefault(culture => culture.Name == Language)?.Name,
        string.IsNullOrEmpty(TimeZone) ? null : TimeZone,
        Enum.TryParse<DayOfWeek>(FirstDay, out var day) ? day : null,
        string.IsNullOrEmpty(Period) ? null : Period);
}
