using Visibeam.Analytics.Properties;
using Visibeam.Domain.Events;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Properties;

public sealed class PropertyLoader(ReportRunner runner)
{
    public const int MostValues = 20;
    public const int RowsPerPage = 20;

    public async Task<PropertyData> LoadAsync(ReportRequest request, PropertySubject subject, CancellationToken cancellationToken)
    {
        var (context, scope) = (request.Context, request.Scope);
        var choices = new PropertyChoices(request.Address);
        var totals = runner.TryAsync(context, session => PropertyTotalsQuery.RunAsync(session, scope, subject, cancellationToken), cancellationToken);
        var table = context.ShowsVisitors
            ? runner.TryAsync(
                context, session => PropertyTableQuery.RunAsync(session, scope, subject, new(choices.Page, RowsPerPage), cancellationToken), cancellationToken)
            : null;
        var names = await runner.TryAsync(context, session => PropertyNamesQuery.RunAsync(session, scope, subject, cancellationToken), cancellationToken);
        var selected = choices.Property is { } wanted && context.Shows(wanted.Name) ? wanted : (names is [var first, ..] ? new(first.Key, first.Kind) : null);
        var values = selected is null ? new() : await LoadValuesAsync(request, subject, selected, choices.Value, cancellationToken);
        return values with { Names = names, Selected = selected, Totals = await totals, Table = table is null ? null : await table };
    }

    private Task<PropertyData> LoadValuesAsync(
        ReportRequest request, PropertySubject subject, PropertyKey selected, string? value, CancellationToken cancellationToken) =>
        selected.Kind switch
        {
            PropertyKind.Number => LoadNumbersAsync(request, subject, selected, cancellationToken),
            PropertyKind.Date => LoadDatesAsync(request, subject, selected, cancellationToken),
            _ => LoadTextsAsync(request, subject, selected, value, cancellationToken),
        };

    private async Task<PropertyData> LoadNumbersAsync(ReportRequest request, PropertySubject subject, PropertyKey selected, CancellationToken cancellationToken)
    {
        var (context, scope) = (request.Context, request.Scope);
        var numbers = runner.TryAsync(
            context, session => NumberQuery.TotalsAsync(session, scope, subject, selected.Name, cancellationToken), cancellationToken);
        var series = runner.TryAsync(
            context, session => NumberQuery.SeriesAsync(session, scope, subject, selected.Name, request.Unit, cancellationToken), cancellationToken);
        return new() { Numbers = await numbers, NumberSeries = await series };
    }

    private async Task<PropertyData> LoadDatesAsync(ReportRequest request, PropertySubject subject, PropertyKey selected, CancellationToken cancellationToken)
    {
        var breakdown = LoadBreakdownAsync(request, subject, selected, cancellationToken);
        var dates = runner.TryAsync(
            request.Context, session => DateQuery.RunAsync(session, request.Scope, subject, selected.Name, cancellationToken), cancellationToken);
        return new() { Breakdown = await breakdown, Dates = await dates };
    }

    private async Task<PropertyData> LoadTextsAsync(
        ReportRequest request, PropertySubject subject, PropertyKey selected, string? value, CancellationToken cancellationToken)
    {
        var breakdown = LoadBreakdownAsync(request, subject, selected, cancellationToken);
        var series = runner.TryAsync(
            request.Context,
            session => PropertySeriesQuery.RunAsync(session, request.Scope, subject, selected, value, request.Unit, cancellationToken),
            cancellationToken);
        return new() { Breakdown = await breakdown, Series = await series };
    }

    private Task<PropertyBreakdown?> LoadBreakdownAsync(
        ReportRequest request, PropertySubject subject, PropertyKey selected, CancellationToken cancellationToken) => runner.TryAsync(
        request.Context,
        session => PropertyBreakdownQuery.RunAsync(session, request.Scope, subject, selected, MostValues, cancellationToken),
        cancellationToken);
}
