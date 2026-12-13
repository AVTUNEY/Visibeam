namespace Visibeam.Client;

public sealed record ShareLink
{
    public required Guid Id { get; init; }

    public required string Name { get; init; }

    public required string Slug { get; init; }

    public required string Path { get; init; }

    public required bool IsOn { get; init; }

    public required bool HasPassword { get; init; }

    public required DateOnly? LastDay { get; init; }

    public required string Zone { get; init; }

    public required string? Range { get; init; }

    public required bool AllowsFilters { get; init; }

    public required bool ShowsNotes { get; init; }

    public required string Theme { get; init; }

    public required IReadOnlyList<string> Sections { get; init; }

    public required IReadOnlyList<string> Properties { get; init; }

    public required IReadOnlyList<string> FrameOrigins { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public required DateTimeOffset UpdatedAt { get; init; }
}
