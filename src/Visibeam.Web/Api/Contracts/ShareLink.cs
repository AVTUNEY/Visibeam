using Visibeam.Domain.Sharing;
using Visibeam.Storage.Configuration;

namespace Visibeam.Web.Api.Contracts;

internal sealed record ShareLink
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

    public required ShareTheme Theme { get; init; }

    public required IReadOnlyList<string> Sections { get; init; }

    public required IReadOnlyList<string> Properties { get; init; }

    public required IReadOnlyList<string> FrameOrigins { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public required DateTimeOffset UpdatedAt { get; init; }

    public static ShareLink Of(Share share) => new()
    {
        Id = share.Id,
        Name = share.Name,
        Slug = share.Slug,
        Path = Paths.Share(share.Slug),
        IsOn = share.IsOn,
        HasPassword = share.PasswordHash is not null,
        LastDay = share.LastDay,
        Zone = share.TimeZone,
        Range = share.Range,
        AllowsFilters = share.AllowsFilters,
        ShowsNotes = share.ShowsNotes,
        Theme = share.Theme,
        Sections = [.. share.Sections.Select(Codes.Policy.ConvertName)],
        Properties = share.Properties,
        FrameOrigins = share.FrameOrigins,
        CreatedAt = share.CreatedAt,
        UpdatedAt = share.UpdatedAt,
    };
}
