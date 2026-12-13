using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;

namespace Visibeam.Conformance.Scenarios;

public sealed class CaseCondition
{
    public required string Key { get; set; }

    public PropertyKind Kind { get; set; } = PropertyKind.Text;

    public PropertyOperator Operator { get; set; }

    public required string Value { get; set; }
}
