using Visibeam.Domain.Reporting;

namespace Visibeam.Conformance.Scenarios;

public sealed class CaseReport
{
    public required string Name { get; set; }

    public string Zone { get; set; } = "UTC";

    public string? Days { get; set; }

    public string? From { get; set; }

    public string? Until { get; set; }

    public BucketUnit Unit { get; set; } = BucketUnit.Day;

    public ComparisonKind Compare { get; set; }

    public List<CaseFilter> Filters { get; set; } = [];

    public List<FilterField> Breakdown { get; set; } = [];

    public bool Segment { get; set; }

    public CaseCohort? Cohort { get; set; }

    public string? Find { get; set; }

    public string? Event { get; set; }

    public string? Page { get; set; }

    public string? Currency { get; set; }

    public List<string> Properties { get; set; } = [];

    public CaseStep? Goal { get; set; }

    public CaseFunnel? Funnel { get; set; }

    public FilterField? By { get; set; }

    public CaseJourney? Journey { get; set; }

    public List<string> Show { get; set; } = [];
}
