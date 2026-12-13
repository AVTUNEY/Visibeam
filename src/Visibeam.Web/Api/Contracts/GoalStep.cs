using Visibeam.Domain.Behaviour;
using Visibeam.Domain.Reporting;

namespace Visibeam.Web.Api.Contracts;

internal sealed record GoalStep(CohortActionKind Kind, string Value, IReadOnlyList<string>? Properties = null)
{
    public static GoalStep Of(ReportStep step) => new(step.Kind, step.Value, step.Properties);

    public ReportStep ToStep() => new(Kind, Value.Trim()) { Properties = Properties ?? [] };
}
