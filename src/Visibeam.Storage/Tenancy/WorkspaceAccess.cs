using Visibeam.Domain.Workspaces;

namespace Visibeam.Storage.Tenancy;

public sealed record WorkspaceAccess
{
    internal WorkspaceAccess(Guid workspaceId, string name, string slug, WorkspaceRole role)
    {
        WorkspaceId = workspaceId;
        Name = name;
        Slug = slug;
        Role = role;
    }

    public Guid WorkspaceId { get; }

    public string Name { get; }

    public string Slug { get; }

    public WorkspaceRole Role { get; }

    public bool CanManageSites => Role >= WorkspaceRole.Member;
}
