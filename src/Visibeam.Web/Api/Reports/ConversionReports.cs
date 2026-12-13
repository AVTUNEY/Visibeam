using Visibeam.Analytics.Conversions;
using Visibeam.Analytics.Funnels;
using Visibeam.Analytics.Goals;
using Visibeam.Domain.Behaviour;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Api.Contracts;

namespace Visibeam.Web.Api.Reports;

internal static class ConversionReports
{
    public static async Task<Reading<Answer<GoalNumbers>>> GoalAsync(ApiReport report, SavedReportDefinition goal) => await report.AnswerAsync(
        (session, scope) => GoalQuery.RunAsync(session, scope, goal.Steps[0], report.Cancellation), GoalNumbers.Of);

    public static async Task<Reading<Answer<FunnelNumbers>>> FunnelAsync(ApiReport report, SavedReportDefinition funnel) => await report.AnswerAsync(
        (session, scope) => FunnelQuery.RunAsync(session, scope, funnel, report.Cancellation), FunnelNumbers.Of);

    public static Task<Reading<Series<ConversionPoint>>> GoalSeriesAsync(ApiReport report, UnitQuery choices, SavedReportDefinition goal) => report.SeriesAsync(
        choices,
        (session, scope, unit) => GoalQuery.SeriesAsync(session, scope, goal.Steps[0], unit, report.Cancellation),
        point => point with { At = report.Local(point.At) });

    public static Task<Reading<Series<ConversionPoint>>> FunnelSeriesAsync(ApiReport report, UnitQuery choices, SavedReportDefinition funnel) => report.SeriesAsync(
        choices,
        (session, scope, unit) => FunnelQuery.SeriesAsync(session, scope, funnel, unit, report.Cancellation),
        point => point with { At = report.Local(point.At) });

    public static async Task<Reading<Rows<GoalValue>>> GoalValuesAsync(ApiReport report, ConversionQuery choices, SavedReportDefinition goal)
    {
        var field = choices.Field?.Value ?? ConversionFields.All[0];
        if (Refuse(field) is { } problem)
        {
            return problem;
        }

        var rows = await report.ReadAsync(session => GoalQuery.BreakdownAsync(session, report.Scope, goal.Steps[0], field, report.Cancellation));
        return new Rows<GoalValue>(report.Period, [.. rows.Select(row => new GoalValue(report.Name(field, row.Value), row.Visitors, row.Converted))]);
    }

    public static async Task<Reading<Rows<FunnelValue>>> FunnelValuesAsync(ApiReport report, ConversionQuery choices, SavedReportDefinition funnel)
    {
        var field = choices.Field?.Value ?? ConversionFields.All[0];
        if (Refuse(field) is { } problem)
        {
            return problem;
        }

        var rows = await report.ReadAsync(session => FunnelQuery.BreakdownAsync(session, report.Scope, funnel, field, report.Cancellation));
        return new Rows<FunnelValue>(report.Period, [.. rows.Select(row => new FunnelValue(report.Name(field, row.Value), row.Visitors))]);
    }

    private static ApiProblem? Refuse(FilterField field) =>
        ConversionFields.All.Contains(field) ? null : ReportRules.InvalidChoice("by", Codes.Of(field), ConversionFields.All.Select(Codes.Of));
}
