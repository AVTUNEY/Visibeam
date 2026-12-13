using Visibeam.Domain.Sharing;

namespace Visibeam.Storage.Shares;

public sealed record ShareDraft
{
    public required string Name { get; init; }

    public string? Slug { get; init; }

    public string? Password { get; init; }

    public bool RemovesPassword { get; init; }

    public DateOnly? LastDay { get; init; }

    public string TimeZone { get; init; } = TimeZoneInfo.Utc.Id;

    public string? Range { get; init; }

    public bool AllowsFilters { get; init; }

    public bool ShowsNotes { get; init; }

    public ShareTheme Theme { get; init; }

    public IReadOnlyList<ShareSection> Sections { get; init; } = [];

    public IReadOnlyList<string> Properties { get; init; } = [];

    public IReadOnlyList<string> FrameOrigins { get; init; } = [];
}
