using Microsoft.Extensions.Localization;
using Visibeam.Components.Formatting;
using Visibeam.Domain.Audiences;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Features.Reports;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Audiences;

public sealed class AudienceWords(IStringLocalizer<Text> text, ReportFormat format)
{
    private readonly ValueNames _names = new(text);

    public string Describe(AudienceDefinition definition)
    {
        var filters = definition.ToFilters();
        var conditions = string.Join(
            $" {text[filters.MatchAny ? "Or" : "And"]} ", filters.Fields.Select(Describe).Concat(filters.Properties.Select(Describe)));
        return definition.Action is { } action ? string.Join(", ", new[] { Describe(action), Period(definition.Range), conditions }.Where(static part => part.Length > 0)) : conditions;
    }

    private string Describe(CohortAction action) => text[$"Action{action.Kind}Words", action.Value];

    private string Describe(ReportFilter filter) =>
        $"{text[$"Field{filter.Field}"]} {text[filter.Operator.ToString()]} {string.Join(", ", filter.Values.Select(value => _names.Of(filter.Field, value)))}";

    private string Describe(PropertyFilter filter) => $"{filter.Key} {text[$"Property{filter.Operator}"]} {filter.Value}";

    private string Period(string? code)
    {
        var selection = RangeSelection.Parse(code) ?? RangeSelection.Default;
        return selection.Preset is { } preset ? text[$"Range{preset}"] : format.Days(selection.First, selection.Last);
    }
}
