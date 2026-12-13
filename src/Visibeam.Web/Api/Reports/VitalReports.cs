using Visibeam.Analytics.Vitals;
using Visibeam.Domain.Monitoring;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Api.Contracts;

namespace Visibeam.Web.Api.Reports;

internal static class VitalReports
{
    public static async Task<Reading<Answer<Listing<VitalNumbers>>>> SummaryAsync(ApiReport report) => await report.AnswerAsync(
        (session, scope) => VitalsSummaryQuery.RunAsync(session, scope, report.Cancellation),
        static vitals => new Listing<VitalNumbers>([.. vitals.Select(VitalNumbers.Of)]));

    public static Task<Reading<Series<VitalPoint>>> SeriesAsync(ApiReport report, VitalQuery choices) => report.SeriesAsync(
        choices,
        (session, scope, unit) => VitalsSeriesQuery.RunAsync(session, scope, choices.Vital?.Value ?? WebVital.Lcp, unit, report.Cancellation),
        point => point with { At = report.Local(point.At) });

    public static async Task<Reading<Rows<VitalValue>>> ListAsync(ApiReport report, VitalListChoices choices)
    {
        var field = choices.Field?.Value ?? FilterField.Path;
        if (!VitalsListQuery.Fields.Contains(field))
        {
            return ReportRules.InvalidChoice("by", Codes.Of(field), VitalsListQuery.Fields.Select(Codes.Of));
        }

        var found = await report.ReadAsync(session => VitalsListQuery.RunAsync(
            session,
            report.Scope,
            choices.Vital?.Value ?? WebVital.Lcp,
            field,
            choices.Order?.Value ?? VitalOrder.Slowest,
            choices.Limit ?? PageQuery.Standard,
            report.Cancellation));
        return new Rows<VitalValue>(report.Period, [.. found.Select(row => new VitalValue(report.Name(field, row.Value), row.Country, row.Spread))]);
    }
}
