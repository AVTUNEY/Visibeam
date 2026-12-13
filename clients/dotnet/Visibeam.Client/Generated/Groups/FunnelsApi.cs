using System.Net.Http.Json;

namespace Visibeam.Client;

public sealed class FunnelsApi
{
    private readonly ApiConnection _connection;

    internal FunnelsApi(ApiConnection connection) => _connection = connection;

    public Task<FunnelList> ListFunnelsAsync(
        Guid siteId, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/funnels", null, null, ApiJsonContext.Default.FunnelList, cancellationToken);

    public Task<Funnel> CreateFunnelAsync(
        Guid siteId, FunnelDraft draft, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Post, $"sites/{siteId}/funnels", JsonContent.Create(draft, ApiJsonContext.Default.FunnelDraft), null, ApiJsonContext.Default.Funnel, cancellationToken);

    public Task<Funnel> GetFunnelAsync(
        Guid siteId, Guid funnelId, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/funnels/{funnelId}", null, null, ApiJsonContext.Default.Funnel, cancellationToken);

    public Task<Funnel> ChangeFunnelAsync(
        Guid siteId, Guid funnelId, FunnelDraft draft, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Put, $"sites/{siteId}/funnels/{funnelId}", JsonContent.Create(draft, ApiJsonContext.Default.FunnelDraft), null, ApiJsonContext.Default.Funnel, cancellationToken);

    public Task DeleteFunnelAsync(
        Guid siteId, Guid funnelId, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Delete, $"sites/{siteId}/funnels/{funnelId}", null, null, cancellationToken);

    public Task<FunnelComparison> GetFunnelNumbersAsync(
        Guid siteId, Guid funnelId, ReportQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/funnels/{funnelId}/numbers", null, query, ApiJsonContext.Default.FunnelComparison, cancellationToken);

    public Task<ConversionSeries> GetFunnelSeriesAsync(
        Guid siteId, Guid funnelId, FunnelSeriesQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/funnels/{funnelId}/series", null, query, ApiJsonContext.Default.ConversionSeries, cancellationToken);

    public Task<FunnelValueReport> GetFunnelValuesAsync(
        Guid siteId, Guid funnelId, FunnelValuesQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/funnels/{funnelId}/values", null, query, ApiJsonContext.Default.FunnelValueReport, cancellationToken);
}
