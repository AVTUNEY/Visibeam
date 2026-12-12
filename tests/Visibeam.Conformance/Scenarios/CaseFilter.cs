using Visibeam.Domain.Reporting;

namespace Visibeam.Conformance.Scenarios;

public sealed class CaseFilter
{
    public FilterField Field { get; set; }

    public FilterOperator Operator { get; set; }

    public List<string> Values { get; set; } = [];
}
