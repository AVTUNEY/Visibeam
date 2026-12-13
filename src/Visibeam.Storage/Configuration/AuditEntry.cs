using Visibeam.Storage.Auditing;

namespace Visibeam.Storage.Configuration;

public sealed class AuditEntry
{
    public Guid Id { get; init; }

    public Guid? WorkspaceId { get; init; }

    public DateTimeOffset OccurredAt { get; init; }

    public AuditAction Action { get; init; }

    public Guid? PersonId { get; init; }

    public string? PersonName { get; init; }

    public string? Subject { get; init; }

    public string? Earlier { get; init; }

    public string? Later { get; init; }
}
