using Microsoft.Extensions.Localization;
using Visibeam.Domain.Accounts;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Auditing;
using Visibeam.Web.Features.Plans;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Auditing;

public sealed class AuditWords(IStringLocalizer<Text> text, PlanWords plans)
{
    public string Action(AuditAction action) => text[$"Audit{action}"];

    public string Details(AuditFact fact)
    {
        var earlier = Value(fact, fact.Earlier);
        var later = Value(fact, fact.Later);
        return (earlier, later) switch
        {
            (null, null) => "",
            (null, { } only) => only,
            ({ } only, null) => only,
            _ => $"{earlier} → {later}",
        };
    }

    private string? Value(AuditFact fact, string? value) => fact.Action switch
    {
        AuditAction.MemberJoined or AuditAction.MemberLeft or AuditAction.MemberRemoved or AuditAction.MemberRoleChanged or AuditAction.InvitationCreated
            or AuditAction.InvitationRevoked when Enum.TryParse<WorkspaceRole>(value, out var role) => text[$"Role{role}"],
        AuditAction.PersonCreated or AuditAction.InstallationRoleChanged when Enum.TryParse<InstallationRole>(value, out var role) => text[$"Installation{role}"],
        AuditAction.PlanChanged when value is not null => plans.Name(value),
        AuditAction.SiteKeepingChanged when value is not null => value.Length == 0 ? text["NoLimit"] : text["DaysKept", value],
        AuditAction.VisitorErased when value is not null => text["RowsErased", value],
        _ => value,
    };
}
