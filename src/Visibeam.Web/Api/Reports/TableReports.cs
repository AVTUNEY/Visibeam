using Visibeam.Analytics.Breakdown;
using Visibeam.Analytics.Changes;
using Visibeam.Analytics.Lists;
using Visibeam.Analytics.Values;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Api.Contracts;
using Visibeam.Web.Features.Breakdown;
using Visibeam.Web.Features.Campaigns;
using Visibeam.Web.Features.Compare;

namespace Visibeam.Web.Api.Reports;

internal static class TableReports
{
    public static Task<Reading<TablePage<ValueRow>>> BreakdownAsync(ApiReport report, FieldsQuery choices)
    {
        var wanted = (choices.Fields ?? "").Split('.', StringSplitOptions.RemoveEmptyEntries);
        var fields = BreakdownFields.Of(report.Address);
        return wanted.Length > 0 && !fields.Select(Codes.Of).SequenceEqual(wanted)
            ? Task.FromResult<Reading<TablePage<ValueRow>>>(ReportRules.InvalidChoice("by", choices.Fields, Codes.All(typeof(FilterField))))
            : ReadAsync(report, choices, new(report.Address, fields, keepsEmpty: true));
    }

    public static Task<Reading<TablePage<ValueRow>>> ListAsync(ApiReport report, TableQuery choices, ListKind kind) =>
        ReadAsync(report, choices, new(report.Address, [ListFields.Of(kind)], keepsEmpty: false));

    public static Task<Reading<TablePage<ValueRow>>> CampaignsAsync(ApiReport report, CampaignQuery choices) =>
        ReadAsync(report, choices, CampaignViews.Choices(report.Address));

    public static async Task<Reading<TablePage<ChangedValue>>> ComparisonAsync(ApiReport report, ChangeQueryChoices table)
    {
        if (report.Request.Before is not { } before)
        {
            return ApiProblems.Invalid(ApiTexts.Of("problem.NothingToCompare"));
        }

        var choices = new CompareChoices(report.Address);
        if (choices.Table.Sort is { } sort && sort != choices.Sort)
        {
            return ReportRules.InvalidChoice("sort", sort, [CompareChoices.NowSort, CompareChoices.BeforeSort, CompareChoices.ChangeSort, CompareChoices.ValueSort]);
        }

        var request = choices.Request(report.Names);
        var found = await report.ReadAsync(session => ChangeQuery.RunAsync(
            session, report.Scope, before.Range, request with { Values = table.Of(request.Values) }, report.Cancellation));
        return report.Page(
            found.Rows.Select(row => new ChangedValue(Values(report, request.Values.Fields, row.Key), row.Key.Country, HeadlineNumbers.Of(row.Now), HeadlineNumbers.Of(row.Before))),
            found.Size,
            table.Request,
            isCompared: true);
    }

    private static async Task<Reading<TablePage<ValueRow>>> ReadAsync(ApiReport report, TableQuery table, BreakdownChoices choices)
    {
        if (choices.Table.Sort is { } sort && sort != choices.Sort)
        {
            return ReportRules.InvalidChoice("sort", sort, [.. BreakdownChoices.Numbers.Select(static item => item.Code), .. choices.Fields.Select(Codes.Of)]);
        }

        var request = choices.Request(report.Names);
        var found = await report.ReadAsync(session => BreakdownQuery.RunAsync(
            session, report.Scope, request with { Values = table.Of(request.Values) }, report.Cancellation));
        return report.Page(
            found.Rows.Select(row => new ValueRow(Values(report, choices.Fields, row.Key), row.Key.Country, HeadlineNumbers.Of(row.Numbers))), found.Size, table.Request);
    }

    private static NamedValue[] Values(ApiReport report, IReadOnlyList<FilterField> fields, ValueKey key) =>
        [.. fields.Select((field, position) => report.Name(field, key.Values[position]))];
}
