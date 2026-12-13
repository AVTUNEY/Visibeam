using Visibeam.Analytics.Events;
using Visibeam.Analytics.Properties;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Features.Properties;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Events;

public sealed class EventsLoader(ReportRunner runner, PropertyLoader properties)
{
    public const int RowsPerPage = 25;

    private const int MostNames = 200;

    public async Task<EventsData> LoadAsync(ReportRequest request, CancellationToken cancellationToken)
    {
        var choices = new EventChoices(request.Address);
        var totals = LoadTotalsAsync(request, request.Scope, choices.Event, cancellationToken);
        var series = LoadSeriesAsync(request, request.Scope, choices.Event, cancellationToken);
        var totalsBefore = request.Before is { } before ? LoadTotalsAsync(request, before, choices.Event, cancellationToken) : null;
        var seriesBefore = request.Before is { } earlier ? LoadSeriesAsync(request, earlier, choices.Event, cancellationToken) : null;
        var details = choices.Event is { } name ? properties.LoadAsync(request, PropertySubject.Events(name), cancellationToken) : null;
        var names = runner.TryAsync(
            request.Context, session => EventNamesQuery.RunAsync(session, request.Scope, MostNames, cancellationToken), cancellationToken);
        var wanted = new EventLogRequest(new(choices.Page, RowsPerPage), choices.Kind, choices.Event, choices.Search);
        var log = request.Context.ShowsVisitors
            ? runner.TryAsync(request.Context, session => EventLogQuery.RunAsync(session, request.Scope, wanted, cancellationToken), cancellationToken)
            : null;
        return new()
        {
            Totals = await totals,
            TotalsBefore = totalsBefore is null ? null : await totalsBefore,
            Series = await series,
            SeriesBefore = seriesBefore is null ? null : await seriesBefore,
            Names = await names,
            Properties = details is null ? null : await details,
            Log = log is null ? null : await log,
        };
    }

    private Task<EventTotals?> LoadTotalsAsync(ReportRequest request, ReportScope scope, string? name, CancellationToken cancellationToken) =>
        runner.TryAsync(request.Context, session => EventTotalsQuery.RunAsync(session, scope, name, cancellationToken), cancellationToken);

    private Task<IReadOnlyList<EventSeriesPoint>?> LoadSeriesAsync(
        ReportRequest request, ReportScope scope, string? name, CancellationToken cancellationToken) => runner.TryAsync(
        request.Context, session => EventSeriesQuery.RunAsync(session, scope, name, request.Unit, cancellationToken), cancellationToken);
}
