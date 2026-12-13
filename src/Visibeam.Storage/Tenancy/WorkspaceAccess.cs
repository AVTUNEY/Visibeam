using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Shares;

namespace Visibeam.Storage.Tenancy;

public sealed record WorkspaceAccess
{
    internal WorkspaceAccess(Guid workspaceId, string name, string slug, WorkspaceRole role, Guid? personId = null)
    {
        WorkspaceId = workspaceId;
        Name = name;
        Slug = slug;
        Role = role;
        PersonId = personId;
    }

    internal WorkspaceAccess(Guid workspaceId, SharedView share)
        : this(workspaceId, "", "", WorkspaceRole.Viewer)
    {
        Share = share;
    }

    public Guid WorkspaceId { get; }

    public string Name { get; }

    public string Slug { get; }

    public WorkspaceRole Role { get; }

    internal Guid? PersonId { get; }

    public SharedView? Share { get; }

    public bool CanManageSites => Share is null && Role >= WorkspaceRole.Member;
}
