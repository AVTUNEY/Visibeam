namespace Visibeam.Client;

public sealed class ReplaysHeatmapsApi
{
    private readonly ApiConnection _connection;

    internal ReplaysHeatmapsApi(ApiConnection connection) => _connection = connection;

    public Task<ReplayPage> ListReplaysAsync(
        Guid siteId, ReplaysQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/replays", null, query, ApiJsonContext.Default.ReplayPage, cancellationToken);

    public Task<HeatPagePage> ListHeatmapPagesAsync(
        Guid siteId, HeatmapPagesQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/heatmaps", null, query, ApiJsonContext.Default.HeatPagePage, cancellationToken);

    public Task<ClickHeatmap> GetClickHeatmapAsync(
        Guid siteId, ClickHeatmapQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/heatmaps/clicks", null, query, ApiJsonContext.Default.ClickHeatmap, cancellationToken);

    public Task<ScrollHeatmap> GetScrollHeatmapAsync(
        Guid siteId, ScrollHeatmapQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/heatmaps/scroll", null, query, ApiJsonContext.Default.ScrollHeatmap, cancellationToken);
}
