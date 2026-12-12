namespace Visibeam.Storage.Configuration;

public sealed class Annotation
{
    public Guid Id { get; init; }

    public Guid WorkspaceId { get; init; }

    public Guid SiteId { get; init; }

    public Guid? PersonId { get; init; }

    public DateTimeOffset OccurredAt { get; set; }

    public bool IsAllDay { get; set; }

    public required string Note { get; set; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset UpdatedAt { get; set; }
}
