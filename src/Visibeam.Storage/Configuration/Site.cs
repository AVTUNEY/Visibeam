namespace Visibeam.Storage.Configuration;

public sealed class Site
{
    public Guid Id { get; init; }

    public Guid WorkspaceId { get; init; }

    public required string Name { get; set; }

    public required string Domain { get; set; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset? DataFrom { get; set; }

    public DateTimeOffset? ResetRequestedAt { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }
}
