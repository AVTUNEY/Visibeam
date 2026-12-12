namespace Visibeam.Conformance.Scenarios;

public sealed class CaseCohort
{
    public required string Days { get; set; }

    public string? Page { get; set; }

    public string? Event { get; set; }

    public List<CaseFilter> Filters { get; set; } = [];
}
