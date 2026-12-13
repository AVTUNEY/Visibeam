using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;

namespace Visibeam.Web.Features.SavedReports;

public sealed class ConditionDraft
{
    public string Key { get; set; } = "";

    public PropertyKind Kind { get; private set; } = PropertyKind.Text;

    public PropertyOperator Operator { get; set; } = PropertyOperator.Is;

    public string Value { get; set; } = "";

    public bool IsComplete => Filter.IsValid;

    public string Code => PropertyFilterCode.Format(Filter);

    private PropertyFilter Filter => new(PropertyOwner.Event, Key.Trim(), Kind, Operator, Value.Trim());

    public static ConditionDraft From(PropertyFilter filter) => new() { Key = filter.Key, Kind = filter.Kind, Operator = filter.Operator, Value = filter.Value };

    public void Change(PropertyKind kind)
    {
        var allowed = PropertyFilter.OperatorsFor(kind);
        Kind = kind;
        Operator = allowed.Contains(Operator) ? Operator : allowed[0];
    }
}
