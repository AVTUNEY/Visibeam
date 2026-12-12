using Visibeam.Analytics.Attribution;
using Visibeam.Analytics.Events;
using Visibeam.Analytics.Headline;
using Visibeam.Analytics.Lists;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Attribution;

public sealed class AttributionLoader(ReportRunner runner)
{
    public const int RowsPerList = 20;

    private const int Offered = 10;

    public async Task<AttributionData> LoadAsync(ReportRequest request, CancellationToken cancellationToken)
    {
        var (context, scope) = (request.Context, request.Scope);
        var choices = new AttributionChoices(request.Address);
        if (choices.Conversion is { } conversion)
        {
            return new()
            {
                Result = await runner.TryAsync(
                    context, session => AttributionQuery.RunAsync(session, scope, conversion, choices.Model, RowsPerList, cancellationToken), cancellationToken),
            };
        }

        var events = runner.TryAsync(context, session => EventNamesQuery.RunAsync(session, scope, Offered, cancellationToken), cancellationToken);
        var pages = runner.TryAsync(context, session => ListQuery.RunAsync(session, scope, ListKind.Pages, Offered, cancellationToken), cancellationToken);
        var totals = runner.TryAsync(context, session => EventTotalsQuery.RunAsync(session, scope, null, cancellationToken), cancellationToken);
        var headline = runner.TryAsync(context, session => HeadlineQuery.RunAsync(session, scope, cancellationToken), cancellationToken);
        return new() { Events = await events, Pages = await pages, EventTotals = await totals, Headline = await headline };
    }
}
