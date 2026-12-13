namespace Visibeam.Client;

public sealed record ShareLinkDraft
{
    public required string Name { get; init; }

    public string? Slug { get; init; }

    public DateOnly? LastDay { get; init; }

    public string? Zone { get; init; }

    public string? Range { get; init; }

    public bool? AllowsFilters { get; init; }

    public bool? ShowsNotes { get; init; }

    public string? Theme { get; init; }

    public IReadOnlyList<string>? Sections { get; init; }

    public IReadOnlyList<string>? Properties { get; init; }

    public IReadOnlyList<string>? FrameOrigins { get; init; }
}
