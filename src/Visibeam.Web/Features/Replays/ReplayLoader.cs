using Visibeam.Analytics.Recording;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Replays;

public sealed class ReplayLoader(ReportRunner runner)
{
    public async Task<ReplayData> LoadAsync(ReportRequest request, Guid visitId, CancellationToken cancellationToken)
    {
        var (context, siteId) = (request.Context, request.Context.Site.Id);
        var lookup = await FindAsync(context, visitId, cancellationToken);
        if (lookup is not { Recording: { } recording })
        {
            return new() { IsMissing = lookup is not null };
        }

        var moments = await runner.TryAsync(
            context, session => VisitMomentsQuery.RunAsync(session, siteId, recording, cancellationToken), cancellationToken);
        return new() { Recording = recording, Moments = moments };
    }

    public Task<RecordingLookup?> FindAsync(SiteContext context, Guid visitId, CancellationToken cancellationToken) =>
        runner.TryAsync(
            context,
            async session => new RecordingLookup(await RecordingQuery.FindAsync(session, context.Site.Id, visitId, cancellationToken)),
            cancellationToken);
}
