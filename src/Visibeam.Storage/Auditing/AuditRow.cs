namespace Visibeam.Storage.Auditing;

public sealed record AuditRow(Guid Id, DateTimeOffset OccurredAt, string? Person, AuditFact Fact, string? Workspace);
