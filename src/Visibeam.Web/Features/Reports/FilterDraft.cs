using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;

namespace Visibeam.Web.Features.Reports;

public sealed class FilterDraft
{
    public FilterSource Source { get; set; }

    public FilterField Field { get; set; } = FilterField.Path;

    public FilterOperator Operator { get; set; } = FilterOperator.Is;

    public string Key { get; set; } = "";

    public PropertyKind Kind { get; set; } = PropertyKind.Text;

    public PropertyOperator PropertyOperator { get; set; } = PropertyOperator.Is;

    public string Value { get; set; } = "";

    public bool IsComplete => Source == FilterSource.Field ? Value.Trim().Length > 0 : Property.IsValid;

    private PropertyFilter Property => new(
        Source == FilterSource.SessionProperty ? PropertyOwner.Session : PropertyOwner.Event, Key.Trim(), Kind, PropertyOperator, Value.Trim());

    public void KeepOperatorValid()
    {
        var allowed = PropertyFilter.OperatorsFor(Kind);
        PropertyOperator = allowed.Contains(PropertyOperator) ? PropertyOperator : allowed[0];
    }

    public ReportAddress AddTo(ReportAddress address) => Source == FilterSource.Field
        ? address.With(new ReportFilter(Field, Operator, [Value.Trim()]))
        : address with { Filters = address.Filters with { Properties = [.. address.Filters.Properties, Property] } };
}
