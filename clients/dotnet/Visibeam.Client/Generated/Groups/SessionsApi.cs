namespace Visibeam.Client;

public sealed class SessionsApi
{
    private readonly ApiConnection _connection;

    internal SessionsApi(ApiConnection connection) => _connection = connection;

    public Task<SessionTotalsComparison> GetSessionTotalsAsync(
        Guid siteId, ReportQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/sessions/totals", null, query, ApiJsonContext.Default.SessionTotalsComparison, cancellationToken);

    public Task<SessionPage> ListSessionsAsync(
        Guid siteId, SessionsQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/sessions", null, query, ApiJsonContext.Default.SessionPage, cancellationToken);

    public Task<PropertyOverview> GetSessionPropertiesAsync(
        Guid siteId, ReportQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/sessions/properties", null, query, ApiJsonContext.Default.PropertyOverview, cancellationToken);

    public Task<PropertyValueCounts> GetSessionPropertyValuesAsync(
        Guid siteId, SessionPropertyValuesQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/sessions/properties/values", null, query, ApiJsonContext.Default.PropertyValueCounts, cancellationToken);

    public Task<PropertySeries> GetSessionPropertySeriesAsync(
        Guid siteId, SessionPropertySeriesQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/sessions/properties/series", null, query, ApiJsonContext.Default.PropertySeries, cancellationToken);

    public Task<PropertyHolderPage> GetSessionPropertyRowsAsync(
        Guid siteId, SessionPropertyRowsQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/sessions/properties/rows", null, query, ApiJsonContext.Default.PropertyHolderPage, cancellationToken);

    public Task<SessionDetails> GetSessionAsync(
        Guid siteId, Guid sessionId, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/sessions/{sessionId}", null, null, ApiJsonContext.Default.SessionDetails, cancellationToken);

    public Task<SessionActivityEventList> GetSessionEventsAsync(
        Guid siteId, Guid sessionId, SessionEventsQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/sessions/{sessionId}/events", null, query, ApiJsonContext.Default.SessionActivityEventList, cancellationToken);
}
