using Visibeam.Domain.Behaviour;

namespace Visibeam.Storage.Configuration;

public sealed class SavedReport
{
    public Guid Id { get; init; }

    public Guid WorkspaceId { get; init; }

    public Guid SiteId { get; init; }

    public SavedReportKind Kind { get; init; }

    public required string Name { get; set; }

    public required SavedReportDefinition Definition { get; set; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset UpdatedAt { get; set; }
}
