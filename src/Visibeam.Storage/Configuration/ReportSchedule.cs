using Visibeam.Domain.Signals;

namespace Visibeam.Storage.Configuration;

public sealed class ReportSchedule
{
    public Guid Id { get; init; }

    public Guid WorkspaceId { get; init; }

    public Guid SiteId { get; init; }

    public ReportRhythm Rhythm { get; set; }

    public short Hour { get; set; }

    public required string TimeZone { get; set; }

    public Guid[] Recipients { get; set; } = [];

    public bool IsPaused { get; set; }

    public DateTimeOffset DueAt { get; set; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset UpdatedAt { get; set; }
}
