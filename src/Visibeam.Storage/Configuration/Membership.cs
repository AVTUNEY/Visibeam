using Visibeam.Domain.Workspaces;

namespace Visibeam.Storage.Configuration;

public sealed class Membership
{
    public Guid WorkspaceId { get; init; }

    public Guid PersonId { get; init; }

    public WorkspaceRole Role { get; set; }

    public DateTimeOffset CreatedAt { get; init; }
}
