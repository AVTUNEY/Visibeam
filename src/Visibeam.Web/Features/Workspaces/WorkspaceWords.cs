using Microsoft.Extensions.Localization;
using Visibeam.Components.Controls;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Workspaces;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Workspaces;

internal static class WorkspaceWords
{
    public static string? Of(WorkspaceProblem problem, IStringLocalizer<Text> text) =>
        problem == WorkspaceProblem.None ? null : text[$"Workspace{problem}"].Value;

    public static IReadOnlyList<SelectOption> Roles(WorkspaceRole giver, IStringLocalizer<Text> text) =>
        [.. Enum.GetValues<WorkspaceRole>().Where(role => giver.CanAssign(role)).Select(role => new SelectOption($"{role}", text[$"Role{role}"]))];
}
