namespace Visibeam.Client;

public sealed class EventsApi
{
    private readonly ApiConnection _connection;

    internal EventsApi(ApiConnection connection) => _connection = connection;

    public Task<EventTotalsComparison> GetEventTotalsAsync(
        Guid siteId, EventTotalsQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/events", null, query, ApiJsonContext.Default.EventTotalsComparison, cancellationToken);

    public Task<EventSeries> GetEventSeriesAsync(
        Guid siteId, EventSeriesQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/events/series", null, query, ApiJsonContext.Default.EventSeries, cancellationToken);

    public Task<EventNameReport> GetEventNamesAsync(
        Guid siteId, EventNamesQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/events/names", null, query, ApiJsonContext.Default.EventNameReport, cancellationToken);

    public Task<EventLogPage> GetEventLogAsync(
        Guid siteId, EventLogQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/events/log", null, query, ApiJsonContext.Default.EventLogPage, cancellationToken);

    public Task<PropertyOverview> GetEventPropertiesAsync(
        Guid siteId, EventPropertiesQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/events/properties", null, query, ApiJsonContext.Default.PropertyOverview, cancellationToken);

    public Task<PropertyValueCounts> GetEventPropertyValuesAsync(
        Guid siteId, EventPropertyValuesQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/events/properties/values", null, query, ApiJsonContext.Default.PropertyValueCounts, cancellationToken);

    public Task<PropertySeries> GetEventPropertySeriesAsync(
        Guid siteId, EventPropertySeriesQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/events/properties/series", null, query, ApiJsonContext.Default.PropertySeries, cancellationToken);

    public Task<PropertyHolderPage> GetEventPropertyRowsAsync(
        Guid siteId, EventPropertyRowsQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/events/properties/rows", null, query, ApiJsonContext.Default.PropertyHolderPage, cancellationToken);
}
