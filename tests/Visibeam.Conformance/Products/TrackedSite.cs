using Visibeam.Conformance.Scenarios;

namespace Visibeam.Conformance.Products;

internal sealed class TrackedSite(HttpClient visitor, string path, ISite reports) : ISite
{
    private static readonly TimeSpan _settling = TimeSpan.FromMilliseconds(50);

    public async Task<Delivery> SendAsync(TrafficEvent item, CancellationToken cancellationToken)
    {
        await TrackedVisit.OpenAsync(visitor, () => Request(item), cancellationToken);
        await Task.Delay(_settling, cancellationToken);
        return Delivery.Accepted;
    }

    public Task<ReportAnswer> ReadAsync(ReportRequest request, CancellationToken cancellationToken) => reports.ReadAsync(request, cancellationToken);

    private HttpRequestMessage Request(TrafficEvent item)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path + item.Url.TrimStart('/'));
        request.Headers.Host = item.Host;
        request.Headers.TryAddWithoutValidation("User-Agent", item.UserAgent);
        request.Headers.TryAddWithoutValidation("X-Forwarded-For", item.Ip);
        request.Headers.TryAddWithoutValidation("Referer", item.Referrer);
        return request;
    }
}
