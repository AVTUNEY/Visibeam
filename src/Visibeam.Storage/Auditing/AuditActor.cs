namespace Visibeam.Storage.Auditing;

public sealed record AuditActor(Guid? PersonId, string? Name)
{
    public static AuditActor Unknown { get; } = new(null, null);
}
