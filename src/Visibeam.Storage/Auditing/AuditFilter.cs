namespace Visibeam.Storage.Auditing;

public sealed record AuditFilter
{
    public static AuditFilter None { get; } = new();

    public AuditAction? Action { get; init; }

    public string? Person { get; init; }

    public DateTimeOffset? From { get; init; }

    public DateTimeOffset? Until { get; init; }

    public Guid? WorkspaceId { get; init; }

    public AuditPosition? After { get; init; }
}
