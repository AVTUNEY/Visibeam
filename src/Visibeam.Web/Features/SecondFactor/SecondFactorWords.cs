using Microsoft.Extensions.Localization;
using Visibeam.Storage.SecondFactors;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.SecondFactor;

internal static class SecondFactorWords
{
    public static string? Of(SecondFactorProblem problem, IStringLocalizer<Text> text) =>
        problem == SecondFactorProblem.None ? null : text[$"SecondFactor{problem}"].Value;
}
