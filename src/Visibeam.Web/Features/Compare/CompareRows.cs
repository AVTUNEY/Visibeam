using Microsoft.Extensions.Localization;
using Visibeam.Analytics.Changes;
using Visibeam.Analytics.Headline;
using Visibeam.Components.Figures;
using Visibeam.Components.Formatting;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Features.Reports;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Compare;

public sealed class CompareRows(ReportAddress address, CompareData data, ReportFormat format, IStringLocalizer<Text> text)
{
    private readonly CompareChoices _choices = new(address);
    private readonly ValueNames _names = new(text);

    public IReadOnlyList<TableColumn> Columns =>
    [
        Column(text[$"Field{data.Field}"], false, CompareChoices.ValueSort),
        Column(text["ThisPeriod"], true, CompareChoices.NowSort),
        Column(text[address.Comparison == ComparisonKind.YearBefore ? "CompareYearBefore" : "ComparePreviousPeriod"], true, CompareChoices.BeforeSort),
        Column(text["Difference"], true, CompareChoices.ChangeSort),
        new(text["ChangeHeader"], IsNumber: true),
    ];

    public IReadOnlyList<TableRow> Rows()
    {
        var total = data.Now is { } headline ? Value(headline) : 0;
        return [.. data.Changes!.Rows.Select(row => Row(row, total))];
    }

    private TableRow Row(ChangeRow row, long total)
    {
        var (value, country) = (row.Key.Values[0], row.Key.Country);
        var (now, before) = (Value(row.Now), Value(row.Before));
        var trend = now > before ? TableTrend.Up : now < before ? TableTrend.Down : TableTrend.None;
        return new(
            [
                new(
                    _names.Of(data.Field, value),
                    address.Choose("page", null).Narrow(data.Field, value, country).Url,
                    ValueMarks.Of(data.Field, value, country),
                    country is null ? null : ValueNames.Country(country)),
                new(format.Number(now), IsQuiet: now == 0),
                new(format.Number(before), IsQuiet: before == 0),
                new(format.Difference(now - before), Trend: trend, IsQuiet: now == before),
                new(Share(now, before), IsQuiet: now == before || before == 0 || now == 0),
            ],
            total == 0 ? 0 : Math.Min(1, (double)now / total));
    }

    private string Share(long now, long before) => (now, before) switch
    {
        (_, 0) => text["OnlyNow"],
        (0, _) => text["OnlyBefore"],
        _ => format.Change((double)(now - before) / before),
    };

    private TableColumn Column(string name, bool isNumber, string code) =>
        _choices.Table.Column(name, isNumber, code, _choices.Sort, CompareChoices.NowSort);

    private long Value(HeadlineResult numbers) => data.Metric == HeadlineMetric.Views ? numbers.Views : numbers.Visitors;
}
