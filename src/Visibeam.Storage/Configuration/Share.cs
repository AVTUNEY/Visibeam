using Visibeam.Domain.Sharing;

namespace Visibeam.Storage.Configuration;

public sealed class Share
{
    public Guid Id { get; init; }

    public Guid WorkspaceId { get; init; }

    public SharedKind Kind { get; init; }

    public Guid? SiteId { get; init; }

    public Guid? BoardId { get; init; }

    public required string Name { get; set; }

    public required string Slug { get; set; }

    public string? PasswordHash { get; set; }

    public DateOnly? LastDay { get; set; }

    public required string TimeZone { get; init; }

    public string? Range { get; set; }

    public bool AllowsFilters { get; set; }

    public bool ShowsNotes { get; set; }

    public ShareTheme Theme { get; set; }

    public string[] Sections { get; set; } = [];

    public string[] Properties { get; set; } = [];

    public string[] FrameOrigins { get; set; } = [];

    public bool IsOn { get; set; }

    public int Revision { get; set; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset UpdatedAt { get; set; }
}
