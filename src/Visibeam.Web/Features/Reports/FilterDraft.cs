using Visibeam.Domain.Reporting;

namespace Visibeam.Web.Features.Reports;

public sealed class FilterDraft
{
    private readonly ReportFilter? _field;
    private readonly PropertyFilter? _property;
    private readonly List<string> _chosen = [];

    public FilterDraft()
    {
    }

    public FilterDraft(ReportFilter filter)
    {
        _field = filter;
        _chosen.AddRange(filter.Values.Count > 1 ? filter.Values : []);
        Field = filter.Field;
        Operator = filter.Operator;
    }

    public FilterDraft(PropertyFilter filter)
    {
        _property = filter;
        Property = PropertyDraft.From(filter);
        Source = filter.Owner == PropertyOwner.Session ? FilterSource.SessionProperty : FilterSource.EventProperty;
    }

    public bool IsEdit => _field is not null || _property is not null;

    public FilterSource Source { get; set; }

    public PropertyOwner Owner => Source == FilterSource.SessionProperty ? PropertyOwner.Session : PropertyOwner.Event;

    public FilterField Field { get; private set; } = FilterField.Path;

    public FilterOperator Operator { get; set; } = FilterOperator.Is;

    public string Value { get; set; } = "";

    public IReadOnlyList<string> Chosen => _chosen;

    public PropertyDraft Property { get; } = new();

    public bool CanTakeMore => _chosen.Count < FilterCode.MostValues - 1;

    public bool IsComplete => Source == FilterSource.Field ? _chosen.Count > 0 || Value.Trim().Length > 0 : Property.ToFilter(Owner).IsValid;

    public static FilterDraft Of(ReportFilter filter, ValueNames names) =>
        new(filter) { Value = filter.Values.Count == 1 ? names.Of(filter.Field, filter.Values[0]) : "" };

    public static FilterDraft Among(IReadOnlyList<FilterField> fields)
    {
        var draft = new FilterDraft { Source = fields.Count == 0 ? FilterSource.EventProperty : FilterSource.Field };
        draft.Change(fields.Count == 0 || fields.Contains(draft.Field) ? draft.Field : fields[0]);
        return draft;
    }

    public static IReadOnlyList<FilterOperator> OperatorsFor(FilterField field) =>
        ValueNames.Has(field) ? [FilterOperator.Is, FilterOperator.IsNot] : Enum.GetValues<FilterOperator>();

    public void Change(FilterField field)
    {
        Field = field;
        Operator = OperatorsFor(field).Contains(Operator) ? Operator : FilterOperator.Is;
        Value = "";
        _chosen.Clear();
    }

    public void Keep(ValueNames names)
    {
        if (Value.Trim() is { Length: > 0 } typed && names.CodeOf(Field, typed) is var code && !_chosen.Contains(code))
        {
            _chosen.Add(code);
        }

        Value = "";
    }

    public void Drop(string value) => _chosen.Remove(value);

    public ReportAddress ApplyTo(ReportAddress address, ValueNames names)
    {
        if (Source != FilterSource.Field)
        {
            var property = Property.ToFilter(Owner);
            return _property is { } earlier ? address.Replace(earlier, property) : WithoutEarlier(address).With(property);
        }

        Keep(names);
        var filter = new ReportFilter(Field, Operator, [.. _chosen]);
        return _field is { } replaced ? address.Replace(replaced, filter) : WithoutEarlier(address).With(filter);
    }

    private ReportAddress WithoutEarlier(ReportAddress address)
    {
        var kept = _field is null ? address : address.Without(_field);
        return _property is null ? kept : kept.Without(_property);
    }
}
