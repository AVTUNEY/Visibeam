using Visibeam.Analytics.Vitals;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Vitals;

public sealed class VitalsLoader(ReportRunner runner)
{
    public const int MostRows = 50;

    public async Task<VitalsData> LoadAsync(ReportRequest request, CancellationToken cancellationToken)
    {
        var choices = new VitalChoices(request.Address);
        var summary = LoadSummaryAsync(request, request.Scope, cancellationToken);
        var series = LoadSeriesAsync(request, request.Scope, choices, cancellationToken);
        var summaryBefore = request.Before is { } before ? LoadSummaryAsync(request, before, cancellationToken) : null;
        var seriesBefore = request.Before is { } earlier ? LoadSeriesAsync(request, earlier, choices, cancellationToken) : null;
        var rows = runner.TryAsync(
            request.Context,
            session => VitalsListQuery.RunAsync(session, request.Scope, choices.Vital, choices.Field, choices.Order, MostRows, cancellationToken),
            cancellationToken);
        return new()
        {
            Summary = await summary,
            SummaryBefore = summaryBefore is null ? null : await summaryBefore,
            Series = await series,
            SeriesBefore = seriesBefore is null ? null : await seriesBefore,
            Rows = await rows,
        };
    }

    private Task<IReadOnlyList<VitalSummary>?> LoadSummaryAsync(ReportRequest request, ReportScope scope, CancellationToken cancellationToken) =>
        runner.TryAsync(request.Context, session => VitalsSummaryQuery.RunAsync(session, scope, cancellationToken), cancellationToken);

    private Task<IReadOnlyList<VitalPoint>?> LoadSeriesAsync(
        ReportRequest request, ReportScope scope, VitalChoices choices, CancellationToken cancellationToken) => runner.TryAsync(
        request.Context, session => VitalsSeriesQuery.RunAsync(session, scope, choices.Vital, request.Unit, cancellationToken), cancellationToken);
}
