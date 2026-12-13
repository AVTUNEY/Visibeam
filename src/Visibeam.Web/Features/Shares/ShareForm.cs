using System.Globalization;
using Visibeam.Domain.Sharing;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Shares;

namespace Visibeam.Web.Features.Shares;

public sealed class ShareForm
{
    private const string DayFormat = "yyyy-MM-dd";

    private static readonly char[] _originSeparators = ['\n', '\r', ',', ' ', ';'];

    public string Name { get; set; } = "";

    public string Slug { get; set; } = "";

    public string Password { get; set; } = "";

    public bool RemovesPassword { get; set; }

    public string LastDay { get; set; } = "";

    public string Range { get; set; } = "";

    public bool AllowsFilters { get; set; } = true;

    public bool ShowsNotes { get; set; }

    public ShareTheme Theme { get; set; }

    public HashSet<ShareSection> Sections { get; } = [ShareSection.Overview];

    public HashSet<string> Properties { get; } = new(StringComparer.Ordinal);

    public string FrameOrigins { get; set; } = "";

    public static ShareForm Of(Share share)
    {
        var form = new ShareForm
        {
            Name = share.Name,
            Slug = share.Slug,
            LastDay = share.LastDay?.ToString(DayFormat, CultureInfo.InvariantCulture) ?? "",
            Range = share.Range ?? "",
            AllowsFilters = share.AllowsFilters,
            ShowsNotes = share.ShowsNotes,
            Theme = share.Theme,
            FrameOrigins = string.Join('\n', share.FrameOrigins),
        };
        form.Sections.Clear();
        form.Sections.UnionWith(Enum.GetValues<ShareSection>().Where(section => share.Sections.Contains(section.ToString())));
        form.Properties.UnionWith(share.Properties);
        return form;
    }

    public ShareDraft ToDraft(string timeZone) => new()
    {
        Name = Name,
        Slug = Slug,
        Password = Password,
        RemovesPassword = RemovesPassword,
        LastDay = DateOnly.TryParseExact(LastDay, DayFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) ? day : null,
        TimeZone = timeZone,
        Range = Range,
        AllowsFilters = AllowsFilters,
        ShowsNotes = ShowsNotes,
        Theme = Theme,
        Sections = [.. Sections],
        Properties = [.. Properties],
        FrameOrigins = FrameOrigins.Split(_originSeparators, StringSplitOptions.RemoveEmptyEntries),
    };
}
