using Visibeam.Domain.Workspaces;

namespace Visibeam.Domain.Tests.Workspaces;

public sealed class WorkspaceRightsTests
{
    [Theory]
    [InlineData(WorkspaceRole.Viewer, WorkspaceRight.ViewReports)]
    [InlineData(WorkspaceRole.Member, WorkspaceRight.ViewReports, WorkspaceRight.ManageSites, WorkspaceRight.ShareReports)]
    [InlineData(
        WorkspaceRole.Manager,
        WorkspaceRight.ViewReports,
        WorkspaceRight.ManageSites,
        WorkspaceRight.ShareReports,
        WorkspaceRight.MoveSites,
        WorkspaceRight.ManageMembers,
        WorkspaceRight.ViewAuditLog,
        WorkspaceRight.ManageBranding)]
    [InlineData(
        WorkspaceRole.Owner,
        WorkspaceRight.ViewReports,
        WorkspaceRight.ManageSites,
        WorkspaceRight.ShareReports,
        WorkspaceRight.MoveSites,
        WorkspaceRight.ManageMembers,
        WorkspaceRight.ViewAuditLog,
        WorkspaceRight.ManageBranding,
        WorkspaceRight.ManageOwners,
        WorkspaceRight.ManageBilling,
        WorkspaceRight.RequireSecondFactor,
        WorkspaceRight.DeleteWorkspace)]
    public void Roles_AllowExactlyTheseThings(WorkspaceRole role, params WorkspaceRight[] expected) =>
        Assert.Equal(expected, Enum.GetValues<WorkspaceRight>().Where(right => role.Allows(right)));

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    [InlineData(99)]
    public void UnknownRoles_AllowNothingAndCannotBeGiven(short value)
    {
        var role = (WorkspaceRole)value;

        Assert.DoesNotContain(Enum.GetValues<WorkspaceRight>(), right => role.Allows(right));
        Assert.DoesNotContain(Enum.GetValues<WorkspaceRole>(), giver => giver.CanAssign(role));
    }

    [Fact]
    public void Managers_GiveEveryRoleExceptOwner()
    {
        Assert.Equal(
            [WorkspaceRole.Viewer, WorkspaceRole.Member, WorkspaceRole.Manager],
            Enum.GetValues<WorkspaceRole>().Where(static role => WorkspaceRole.Manager.CanAssign(role)));
        Assert.DoesNotContain(Enum.GetValues<WorkspaceRole>(), static role => WorkspaceRole.Member.CanAssign(role));
        Assert.All(Enum.GetValues<WorkspaceRole>(), static role => Assert.True(WorkspaceRole.Owner.CanAssign(role)));
    }
}
