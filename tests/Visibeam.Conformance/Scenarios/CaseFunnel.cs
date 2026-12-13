using Visibeam.Domain.Behaviour;

namespace Visibeam.Conformance.Scenarios;

public sealed class CaseFunnel
{
    public int Window { get; set; } = 60;

    public bool Strict { get; set; }

    public List<CaseStep> Steps { get; set; } = [];

    public SavedReportDefinition ToDefinition() => SavedReportDefinition.Funnel([.. Steps.Select(static step => step.ToStep())], Window, Strict);
}
