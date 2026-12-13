using Microsoft.Extensions.Localization;
using Visibeam.Analytics.Breakdown;
using Visibeam.Components.Figures;
using Visibeam.Components.Formatting;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Features.Reports;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Breakdown;

public sealed class BreakdownRows(ReportAddress address, IReadOnlyList<FilterField> fields, BreakdownChoices choices, ReportFormat format, IStringLocalizer<Text> text)
{
    private readonly ValueNames _names = new(text);

    public IReadOnlyList<TableColumn> Columns =>
    [
        .. fields.Select(item => choices.Table.Column(text[$"Field{item}"], false, BreakdownFields.Code(item), choices.Sort, BreakdownChoices.Standard)),
        .. BreakdownChoices.Numbers.Select(item => choices.Table.Column(text[$"{item.Column}"], true, item.Code, choices.Sort, BreakdownChoices.Standard)),
    ];

    public IReadOnlyList<TableRow> Rows(BreakdownData data)
    {
        var total = data.Headline?.Visitors ?? 0;
        return
        [
            .. data.Result!.Rows.Select(row => new TableRow(
                [.. fields.Select((field, position) => Value(field, row.Key.Values[position], CountryOf(row))), .. Numbers(row)],
                total == 0 ? 0 : Math.Min(1, (double)row.Numbers.Visitors / total))),
        ];
    }

    private string? CountryOf(BreakdownRow row) =>
        fields.Zip(row.Key.Values).Where(static pair => pair.First == FilterField.Country).Select(static pair => pair.Second).FirstOrDefault() ?? row.Key.Country;

    private TableCell Value(FilterField field, string value, string? country)
    {
        if (value.Length == 0)
        {
            return new(text["NotSet"], IsQuiet: true);
        }

        var itsCountry = field is FilterField.Region or FilterField.City ? country : null;
        return new(
            _names.Of(field, value),
            address.Narrow(field, value, itsCountry).Url,
            ValueMarks.Of(field, value, country),
            itsCountry is null ? null : ValueNames.Country(itsCountry));
    }

    private IEnumerable<TableCell> Numbers(BreakdownRow row) =>
    [
        new(format.Number(row.Numbers.Visitors)),
        new(format.Number(row.Numbers.Visits)),
        new(format.Number(row.Numbers.Views)),
        new(format.Percent(row.Numbers.BounceRate)),
        new(format.Duration(row.Numbers.AverageVisitSeconds)),
    ];
}
