using Visibeam.Domain.Behaviour;
using Visibeam.Domain.Reporting;

namespace Visibeam.Web.Features.SavedReports;

public sealed class StepDraft
{
    public CohortActionKind Kind { get; set; } = CohortActionKind.Page;

    public string Value { get; set; } = "";

    public List<ConditionDraft> Conditions { get; } = [];

    public bool IsComplete => CanMatch && (Kind == CohortActionKind.Page || Conditions.All(static condition => condition.IsComplete));

    public bool CanMatch => new ReportStep(Kind, Value.Trim()).CanMatch;

    public static StepDraft From(ReportStep step)
    {
        var draft = new StepDraft { Kind = step.Kind, Value = step.Value };
        draft.Conditions.AddRange(step.ToConditions().Select(ConditionDraft.From));
        return draft;
    }

    public ReportStep ToStep() => new(Kind, Value.Trim())
    {
        Properties = Kind == CohortActionKind.Event ? [.. Conditions.Select(static condition => condition.Code)] : [],
    };
}
