namespace Visibeam.Storage.Auditing;

public sealed record AuditFact(AuditAction Action, string? Subject = null, string? Earlier = null, string? Later = null);
