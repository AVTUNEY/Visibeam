using Visibeam.Analytics.Properties;
using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;

namespace Visibeam.Web.Features.Reports;

public sealed class PropertyDraft
{
    public string Key { get; private set; } = "";

    public PropertyKind Kind { get; private set; } = PropertyKind.Text;

    public PropertyOperator Operator { get; set; } = PropertyOperator.Is;

    public string Value { get; set; } = "";

    public static PropertyDraft From(PropertyFilter filter) => new() { Key = filter.Key, Kind = filter.Kind, Operator = filter.Operator, Value = filter.Value };

    public PropertyFilter ToFilter(PropertyOwner owner) => new(owner, Key.Trim(), Kind, Operator, Value.Trim());

    public void Name(string key, IReadOnlyList<PropertyName> known)
    {
        var isNew = key != Key;
        Key = key;
        PropertyKind[] kinds = [.. known.Where(name => name.Key == key.Trim()).Select(static name => name.Kind)];
        if (kinds.Length > 0 && (isNew || !kinds.Contains(Kind)))
        {
            Change(kinds[0]);
        }
    }

    public void Change(PropertyKind kind)
    {
        var allowed = PropertyFilter.OperatorsFor(kind);
        Kind = kind;
        Operator = allowed.Contains(Operator) ? Operator : allowed[0];
    }
}
