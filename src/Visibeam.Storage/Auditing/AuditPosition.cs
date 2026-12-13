namespace Visibeam.Storage.Auditing;

public sealed record AuditPosition(DateTimeOffset OccurredAt, Guid Id);
