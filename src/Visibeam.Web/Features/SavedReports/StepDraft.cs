using Visibeam.Domain.Behaviour;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.SavedReports;

public sealed class StepDraft
{
    public CohortActionKind Kind { get; set; } = CohortActionKind.Page;

    public string Value { get; set; } = "";

    public List<PropertyDraft> Conditions { get; } = [];

    public bool IsComplete => CanMatch && (Kind == CohortActionKind.Page || Conditions.All(IsValid));

    public bool CanMatch => new ReportStep(Kind, Value.Trim()).CanMatch;

    public static bool IsValid(PropertyDraft condition) => condition.ToFilter(PropertyOwner.Event).IsValid;

    public static StepDraft From(ReportStep step)
    {
        var draft = new StepDraft { Kind = step.Kind, Value = step.Value };
        draft.Conditions.AddRange(step.ToConditions().Select(PropertyDraft.From));
        return draft;
    }

    public ReportStep ToStep() => new(Kind, Value.Trim())
    {
        Properties = Kind == CohortActionKind.Event ? [.. Conditions.Select(static condition => PropertyFilterCode.Format(condition.ToFilter(PropertyOwner.Event)))] : [],
    };
}
