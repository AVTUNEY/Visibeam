using Visibeam.Collector.Collecting;
using Visibeam.Domain.Sites;
using Visibeam.Ingestion.Payloads;
using Visibeam.Ingestion.Sites;

namespace Visibeam.Collector.Opening;

internal sealed class OpeningRecorder(EventCollector collector, ClientRequest client, TimeProvider clock)
{
    private static readonly TimeSpan _longestWait = TimeSpan.FromMilliseconds(250);

    public async Task RecordAsync(CollectedSite site, HttpContext context)
    {
        if (!HttpMethods.IsGet(context.Request.Method))
        {
            return;
        }

        var payload = new EventPayload
        {
            Site = site.Id,
            Url = TrackedPaths.Of(site.Kind, site.Slug) + context.Request.QueryString,
            Host = context.Request.Host.Value,
            Referrer = context.Request.Headers.Referer,
        };
        await Task.WhenAny(collector.StoreAsync(payload, site, client.Origin(context)), Task.Delay(_longestWait, clock));
    }
}
