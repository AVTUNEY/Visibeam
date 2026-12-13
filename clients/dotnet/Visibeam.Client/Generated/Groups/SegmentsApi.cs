using System.Net.Http.Json;

namespace Visibeam.Client;

public sealed class SegmentsApi
{
    private readonly ApiConnection _connection;

    internal SegmentsApi(ApiConnection connection) => _connection = connection;

    public Task<SegmentList> ListSegmentsAsync(
        Guid siteId, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/segments", null, null, ApiJsonContext.Default.SegmentList, cancellationToken);

    public Task<Segment> CreateSegmentAsync(
        Guid siteId, SegmentDraft draft, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Post, $"sites/{siteId}/segments", JsonContent.Create(draft, ApiJsonContext.Default.SegmentDraft), null, ApiJsonContext.Default.Segment, cancellationToken);

    public Task<Segment> GetSegmentAsync(
        Guid siteId, Guid segmentId, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/segments/{segmentId}", null, null, ApiJsonContext.Default.Segment, cancellationToken);

    public Task<Segment> ChangeSegmentAsync(
        Guid siteId, Guid segmentId, SegmentDraft draft, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Put, $"sites/{siteId}/segments/{segmentId}", JsonContent.Create(draft, ApiJsonContext.Default.SegmentDraft), null, ApiJsonContext.Default.Segment, cancellationToken);

    public Task DeleteSegmentAsync(
        Guid siteId, Guid segmentId, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Delete, $"sites/{siteId}/segments/{segmentId}", null, null, cancellationToken);
}
