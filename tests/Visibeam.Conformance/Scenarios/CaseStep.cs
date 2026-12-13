using Visibeam.Domain.Behaviour;
using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;

namespace Visibeam.Conformance.Scenarios;

public sealed class CaseStep
{
    public string? Page { get; set; }

    public string? Event { get; set; }

    public List<CaseCondition> Where { get; set; } = [];

    public ReportStep ToStep() => new(Event is null ? CohortActionKind.Page : CohortActionKind.Event, Event ?? Page!)
    {
        Properties = [.. Where.Select(static item => PropertyFilterCode.Format(new(PropertyOwner.Event, item.Key, item.Kind, item.Operator, item.Value)))],
    };
}
