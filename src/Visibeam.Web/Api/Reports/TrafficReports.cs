using Visibeam.Analytics.Explaining;
using Visibeam.Analytics.Headline;
using Visibeam.Analytics.Retention;
using Visibeam.Analytics.Series;
using Visibeam.Analytics.Weekly;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Configuration;
using Visibeam.Web.Api.Contracts;

namespace Visibeam.Web.Api.Reports;

internal static class TrafficReports
{
    public static async Task<Reading<Answer<HeadlineNumbers>>> OverviewAsync(ApiReport report) => await report.AnswerAsync(
        (session, scope) => HeadlineQuery.RunAsync(session, scope, report.Cancellation), HeadlineNumbers.Of);

    public static Task<Reading<Series<TrafficPoint>>> SeriesAsync(ApiReport report, UnitQuery choices) => report.SeriesAsync(
        choices,
        (session, scope, unit) => SeriesQuery.RunAsync(session, scope, unit, report.Cancellation),
        point => new TrafficPoint(report.Local(point.At), point.Visitors, point.Views));

    public static async Task<Reading<Rows<WeeklyVisitors>>> WeeklyAsync(ApiReport report)
    {
        var hours = await report.ReadAsync(session => WeeklyQuery.RunAsync(session, report.Scope, report.Cancellation));
        return new Rows<WeeklyVisitors>(report.Period, [.. hours.Select(static hour => new WeeklyVisitors(hour.Day, hour.Hour, hour.Visitors))]);
    }

    public static async Task<Reading<Rows<RetentionRow>>> RetentionAsync(ApiReport report)
    {
        var days = await report.ReadAsync(session => RetentionQuery.RunAsync(session, report.Scope, report.Cancellation));
        return new Rows<RetentionRow>(report.Period, [.. days.Select(RetentionRow.Of)]);
    }

    public static async Task<Reading<ChangeExplanation>> ExplanationAsync(ApiReport report, MetricQuery choices)
    {
        if (report.Request.Before is not { } before)
        {
            return ApiProblems.Invalid(ApiTexts.Of("problem.NothingToCompare"));
        }

        var metric = choices.Metric?.Value ?? HeadlineMetric.Visitors;
        var range = report.Scope.Range;
        var scope = report.Scope with { Range = range with { Until = report.Request.Now < range.Until ? report.Request.Now : range.Until } };
        var found = await report.ReadAsync(
            session => ExplanationQuery.RunAsync(session, scope, before.Range, metric, report.Site.Kind, report.Cancellation));
        return new ChangeExplanation(
            report.Period,
            report.ComparedPeriod!,
            metric,
            found.Now,
            found.Before,
            found.Difference,
            found.NormalVariation,
            found.HasMoved,
            [.. found.Causes.Select(cause => new ExplanationCause(report.Name(cause.Field, cause.Value), cause.Now, cause.Before, cause.Difference, cause.Share))]);
    }
}
