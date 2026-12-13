using Visibeam.Analytics.Events;
using Visibeam.Analytics.Properties;
using Visibeam.Analytics.Querying;
using Visibeam.Domain.Events;
using Visibeam.Web.Api.Contracts;
using Visibeam.Web.Features.Properties;

namespace Visibeam.Web.Api.Reports;

internal static class PropertyReports
{
    public static Task<Reading<PropertyOverview>> NamesAsync(ApiReport report, PropertySubject subject) => report.ReadAsync<Reading<PropertyOverview>>(async session =>
    {
        var totals = await PropertyTotalsQuery.RunAsync(session, report.Scope, subject, report.Cancellation);
        return new PropertyOverview(
            report.Period,
            totals.Holders,
            totals.Values,
            [
                .. (await PropertyNamesQuery.RunAsync(session, report.Scope, subject, report.Cancellation))
                    .Select(static name => new PropertyNameCount($"{Codes.Of(name.Kind)}.{name.Key}", name.Key, name.Kind, name.Count)),
            ]);
    });

    public static async Task<Reading<PropertyValueCounts>> ValuesAsync(ApiReport report, int? most, PropertySubject subject)
    {
        if (new PropertyChoices(report.Address).Property is not { } property)
        {
            return ApiProblems.Invalid(ApiTexts.Of("problem.PropertyRequired"));
        }

        var limit = most ?? PageQuery.Standard;
        var answer = new PropertyValueCounts(report.Period, property.Name, property.Kind);
        return await report.ReadAsync(async session => property.Kind switch
        {
            PropertyKind.Number => answer with { Numbers = await NumberQuery.TotalsAsync(session, report.Scope, subject, property.Name, report.Cancellation) },
            _ => answer with { Values = await PropertyBreakdownQuery.RunAsync(session, report.Scope, subject, property, limit, report.Cancellation) },
        });
    }

    public static async Task<Reading<Series<PropertySeriesPoint>>> SeriesAsync(
        ApiReport report, UnitQuery choices, string? value, PropertySubject subject) =>
        new PropertyChoices(report.Address).Property is { } property
            ? await report.SeriesAsync(
                choices,
                (session, scope, unit) => PropertySeriesQuery.RunAsync(session, scope, subject, property, value, unit, report.Cancellation),
                point => point with { At = report.Local(point.At) })
            : ApiProblems.Invalid(ApiTexts.Of("problem.PropertyRequired"));

    public static async Task<Reading<TablePage<PropertyHolder>>> RowsAsync(ApiReport report, PageRequest page, PropertySubject subject)
    {
        var found = await report.ReadAsync(session => PropertyTableQuery.RunAsync(session, report.Scope, subject, page, report.Cancellation));
        return report.Page(
            found.Rows.Select(static row => new PropertyHolder(row.Id, row.SessionId, row.At, row.EventName, row.Path, [.. row.Properties.Select(PropertyValue.Of)])),
            found.Total,
            page);
    }
}
