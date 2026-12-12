using Visibeam.Analytics.Headline;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Audiences;

public sealed class AudiencesLoader(ReportRunner runner)
{
    private const int QueriesAtOnce = 4;

    public async Task<AudiencesData> LoadAsync(ReportRequest request, CancellationToken cancellationToken)
    {
        var choices = new AudienceChoices(request.Address, request.Context);
        if (choices.IsEditing)
        {
            var filters = request.Address.Filters with { ExcludeBounces = false };
            return new([], choices.Kind == Domain.Audiences.AudienceKind.Segment && !filters.IsEmpty ? await CountAsync(request, filters, cancellationToken) : null);
        }

        var visitors = new Dictionary<Guid, long?>();
        foreach (var group in request.Context.Audiences.Chunk(QueriesAtOnce))
        {
            var counts = await Task.WhenAll(group.Select(audience => CountAsync(
                request,
                ReportRunner.Narrow(FilterSet.None, audience, request.Context, request.Now, request.Activity?.FirstEventAt),
                cancellationToken)));
            foreach (var (audience, count) in group.Zip(counts))
            {
                visitors[audience.Id] = count;
            }
        }

        return new(visitors, null);
    }

    private async Task<long?> CountAsync(ReportRequest request, FilterSet filters, CancellationToken cancellationToken)
    {
        var range = ReportRunner.Resolve(RangeSelection.Of(RangePreset.Last30Days), request.Context, request.Now, null);
        var scope = request.Scope with { Range = range, Filters = filters };
        var headline = await runner.TryAsync(request.Context, session => HeadlineQuery.RunAsync(session, scope, cancellationToken), cancellationToken);
        return headline?.Visitors;
    }
}
