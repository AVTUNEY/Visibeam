using Visibeam.Domain.Workspaces;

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

    public Guid WorkspaceId { get; }

    public string Name { get; }

    public string Slug { get; }

    public WorkspaceRole Role { get; }

    public Guid? PersonId { get; }

    public string? PersonName { get; }

    public bool IsThroughKey { get; }

    public bool CanManageSites => Allows(WorkspaceRight.ManageSites);

    public bool Allows(WorkspaceRight right) => Role.Allows(right);
}
