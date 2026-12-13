using Microsoft.Extensions.Localization;
using Visibeam.Components.Controls;
using Visibeam.Domain.Accounts;
using Visibeam.Storage.Administration;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Administration;

internal static class AdministrationWords
{
    public static string? Of(AdministrationProblem problem, IStringLocalizer<Text> text) =>
        problem == AdministrationProblem.None ? null : text[$"Administration{problem}"].Value;

    public static IReadOnlyList<SelectOption> Roles(IStringLocalizer<Text> text) =>
        [.. Enum.GetValues<InstallationRole>().Select(role => new SelectOption($"{role}", text[$"Installation{role}"]))];
}
