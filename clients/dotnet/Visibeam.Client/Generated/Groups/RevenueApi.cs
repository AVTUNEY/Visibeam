namespace Visibeam.Client;

public sealed class RevenueApi
{
    private readonly ApiConnection _connection;

    internal RevenueApi(ApiConnection connection) => _connection = connection;

    public Task<RevenueAnswer> GetRevenueAsync(
        Guid siteId, RevenueQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/revenue", null, query, ApiJsonContext.Default.RevenueAnswer, cancellationToken);

    public Task<RevenueSeries> GetRevenueSeriesAsync(
        Guid siteId, RevenueSeriesQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/revenue/series", null, query, ApiJsonContext.Default.RevenueSeries, cancellationToken);

    public Task<RevenueEventReport> GetRevenueEventsAsync(
        Guid siteId, RevenueEventsQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/revenue/events", null, query, ApiJsonContext.Default.RevenueEventReport, cancellationToken);

    public Task<RevenueValueReport> GetRevenueValuesAsync(
        Guid siteId, RevenueValuesQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/revenue/values", null, query, ApiJsonContext.Default.RevenueValueReport, cancellationToken);

    public Task<BuyerPage> GetBuyersAsync(
        Guid siteId, BuyersQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/revenue/buyers", null, query, ApiJsonContext.Default.BuyerPage, cancellationToken);
}
