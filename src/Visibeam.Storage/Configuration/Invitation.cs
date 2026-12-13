using Visibeam.Domain.Workspaces;

namespace Visibeam.Storage.Configuration;

public sealed class Invitation
{
    public Guid Id { get; init; }

    public Guid WorkspaceId { get; init; }

    public required byte[] CodeHash { get; init; }

    public WorkspaceRole Role { get; init; }

    public Guid CreatedBy { get; init; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset? ExpiresAt { get; init; }
}
