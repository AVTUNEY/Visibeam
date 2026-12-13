using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Shares;

namespace Visibeam.Storage.Tenancy;

public sealed record WorkspaceAccess
{
    internal WorkspaceAccess(Guid workspaceId, string name, string slug, WorkspaceRole role, Guid? personId = null, string? personName = null, bool isThroughKey = false)
    {
        WorkspaceId = workspaceId;
        Name = name;
        Slug = slug;
        Role = role;
        PersonId = personId;
        PersonName = personName;
        IsThroughKey = isThroughKey;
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

    public Guid? PersonId { get; }

    public SharedView? Share { get; }

    public string? PersonName { get; }

    public bool IsThroughKey { get; }

    public bool CanManageSites => Allows(WorkspaceRight.ManageSites);

    public bool Allows(WorkspaceRight right) => Share is null && Role.Allows(right);
}
