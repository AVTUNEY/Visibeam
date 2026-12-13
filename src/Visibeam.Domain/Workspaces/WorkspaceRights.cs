using System.Collections.Frozen;

namespace Visibeam.Domain.Workspaces;

public static class WorkspaceRights
{
    private static readonly FrozenDictionary<WorkspaceRight, WorkspaceRole> _leastRole = new Dictionary<WorkspaceRight, WorkspaceRole>
    {
        [WorkspaceRight.ViewReports] = WorkspaceRole.Viewer,
        [WorkspaceRight.ManageSites] = WorkspaceRole.Member,
        [WorkspaceRight.ShareReports] = WorkspaceRole.Member,
        [WorkspaceRight.MoveSites] = WorkspaceRole.Manager,
        [WorkspaceRight.ManageMembers] = WorkspaceRole.Manager,
        [WorkspaceRight.ViewAuditLog] = WorkspaceRole.Manager,
        [WorkspaceRight.ManageBranding] = WorkspaceRole.Manager,
        [WorkspaceRight.ManageOwners] = WorkspaceRole.Owner,
        [WorkspaceRight.ManageBilling] = WorkspaceRole.Owner,
        [WorkspaceRight.RequireSecondFactor] = WorkspaceRole.Owner,
        [WorkspaceRight.DeleteWorkspace] = WorkspaceRole.Owner,
    }.ToFrozenDictionary();

    public static bool Allows(this WorkspaceRole role, WorkspaceRight right) => Enum.IsDefined(role) && role >= _leastRole[right];

    public static bool CanAssign(this WorkspaceRole role, WorkspaceRole target) =>
        Enum.IsDefined(target) && role.Allows(target == WorkspaceRole.Owner ? WorkspaceRight.ManageOwners : WorkspaceRight.ManageMembers);
}
