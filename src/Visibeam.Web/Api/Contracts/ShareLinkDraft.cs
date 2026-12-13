using Visibeam.Domain.Sharing;
using Visibeam.Storage.Shares;

namespace Visibeam.Web.Api.Contracts;

internal sealed record ShareLinkDraft(
    string Name,
    string? Slug = null,
    DateOnly? LastDay = null,
    string? Zone = null,
    string? Range = null,
    bool AllowsFilters = false,
    bool ShowsNotes = false,
    ShareTheme Theme = ShareTheme.System,
    IReadOnlyList<ShareSection>? Sections = null,
    IReadOnlyList<string>? Properties = null,
    IReadOnlyList<string>? FrameOrigins = null)
{
    public ShareDraft ToDraft(TimeZoneInfo zone) => new()
    {
        Name = Name,
        Slug = Slug,
        LastDay = LastDay,
        TimeZone = zone.Id,
        Range = Range,
        AllowsFilters = AllowsFilters,
        ShowsNotes = ShowsNotes,
        Theme = Theme,
        Sections = Sections ?? [],
        Properties = Properties ?? [],
        FrameOrigins = FrameOrigins ?? [],
    };
}
