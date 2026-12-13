using Visibeam.Collector.Recording;
using Visibeam.Ingestion.Monitoring;
using Visibeam.Ingestion.Payloads;
using Visibeam.Ingestion.Queueing;
using Visibeam.Ingestion.Sites;

namespace Visibeam.Collector.Collecting;

internal sealed class EventCollector(SiteDirectory sites, EventFactory factory, EventIntake intake, CollectorMetrics metrics, ErrorAllowance errors, RecorderInvitations recorders, TimeProvider clock)
{
    public async Task<CollectResult> CollectAsync(EventPayload payload, RequestOrigin origin, CancellationToken cancellationToken)
    {
        if (payload.Site == Guid.Empty)
        {
            return Reject(StatusCodes.Status400BadRequest, PayloadProblem.MissingSite);
        }

        var lookup = await sites.FindAsync(payload.Site, cancellationToken);
        if (lookup.Site is null)
        {
            return lookup.IsAvailable
                ? Reject(StatusCodes.Status404NotFound, PayloadProblem.UnknownSite)
                : new(StatusCodes.Status503ServiceUnavailable, CollectResponse.Retry);
        }

        if (payload.Kind == PayloadKinds.Error && !errors.TryTake(lookup.Site.Id))
        {
            return Reject(StatusCodes.Status429TooManyRequests, PayloadProblem.TooManyErrors);
        }

        return await StoreAsync(payload, lookup.Site, origin);
    }

    public async Task<CollectResult> StoreAsync(EventPayload payload, CollectedSite site, RequestOrigin origin)
    {
        if (site.RefusedUntil is { } end && clock.GetUtcNow() < end)
        {
            return Reject(StatusCodes.Status402PaymentRequired, PayloadProblem.QuotaReached);
        }

        var outcome = factory.Create(payload, site, origin);
        if (outcome.Problem is not null)
        {
            return Reject(StatusCodes.Status400BadRequest, outcome.Problem);
        }

        if (outcome.Event is null)
        {
            metrics.Ignored();
            return new(StatusCodes.Status200OK, CollectResponse.Ignored);
        }

        var written = await intake.EnqueueAsync(outcome.Event);
        return written == WriteResult.Stored && !payload.HasServerSideFields && recorders.For(site, outcome.Event) is { } invitation
            ? new(StatusCodes.Status200OK, CollectResponse.Stored with { Recorder = invitation })
            : Answer(written);
    }

    private CollectResult Answer(WriteResult result)
    {
        switch (result)
        {
            case WriteResult.Stored or WriteResult.Spooled:
                return new(StatusCodes.Status200OK, CollectResponse.Stored);
            case WriteResult.Refused:
                return new(StatusCodes.Status500InternalServerError, CollectResponse.Failed);
            case WriteResult.QueueFull:
                metrics.QueueFull();
                return new(StatusCodes.Status503ServiceUnavailable, CollectResponse.Retry);
            default:
                return new(StatusCodes.Status503ServiceUnavailable, CollectResponse.Retry);
        }
    }

    private CollectResult Reject(int statusCode, PayloadProblem problem)
    {
        metrics.Rejected(problem.Code);
        return new(statusCode, new("rejected", problem.Code, problem.Message));
    }
}
