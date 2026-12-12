using Visibeam.Domain.Behaviour;
using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;

namespace Visibeam.Storage.SavedReports;

internal static class SavedReportRules
{
    public const int LongestName = 100;
    public const int MostReports = 50;

    public static SavedReportProblem Check(SavedReportKind kind, string name, SavedReportDefinition definition)
    {
        if (name.Trim().Length is 0 or > LongestName)
        {
            return SavedReportProblem.NameRequired;
        }

        var steps = definition.Steps;
        if (kind == SavedReportKind.Goal ? steps.Count != 1 : steps.Count is < SavedReportDefinition.FewestSteps or > SavedReportDefinition.MostSteps)
        {
            return SavedReportProblem.StepCount;
        }

        if (!steps.All(IsComplete))
        {
            return SavedReportProblem.StepIncomplete;
        }

        return kind == SavedReportKind.Funnel && definition.WindowMinutes is < 1 or > SavedReportDefinition.LongestWindow
            ? SavedReportProblem.WindowInvalid
            : SavedReportProblem.None;
    }

    private static bool IsComplete(ReportStep step) =>
        Enum.IsDefined(step.Kind)
        && step.CanMatch
        && step.Value.Length <= FieldLengths.Url
        && step.Properties.Count <= SavedReportDefinition.MostConditions
        && step.Properties.All(static code => PropertyFilterCode.Parse(code) is { Owner: PropertyOwner.Event });
}
