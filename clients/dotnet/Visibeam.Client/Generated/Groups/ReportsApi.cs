namespace Visibeam.Client;

public sealed class ReportsApi
{
    private readonly ApiConnection _connection;

    internal ReportsApi(ApiConnection connection) => _connection = connection;

    public Task<HeadlineComparison> GetOverviewAsync(
        Guid siteId, ReportQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/overview", null, query, ApiJsonContext.Default.HeadlineComparison, cancellationToken);

    public Task<TrafficSeries> GetTrafficSeriesAsync(
        Guid siteId, TrafficSeriesQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/series", null, query, ApiJsonContext.Default.TrafficSeries, cancellationToken);

    public Task<WeeklyVisitorsReport> GetWeeklyVisitorsAsync(
        Guid siteId, ReportQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/weekly", null, query, ApiJsonContext.Default.WeeklyVisitorsReport, cancellationToken);

    public Task<RetentionReport> GetRetentionAsync(
        Guid siteId, ReportQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/retention", null, query, ApiJsonContext.Default.RetentionReport, cancellationToken);

    public Task<ChangeExplanation> GetExplanationAsync(
        Guid siteId, ExplanationQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/explanation", null, query, ApiJsonContext.Default.ChangeExplanation, cancellationToken);

    public Task<ValuePage> GetBreakdownAsync(
        Guid siteId, BreakdownQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/breakdown", null, query, ApiJsonContext.Default.ValuePage, cancellationToken);

    public Task<ValuePage> GetCampaignsAsync(
        Guid siteId, CampaignsQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/campaigns", null, query, ApiJsonContext.Default.ValuePage, cancellationToken);

    public Task<ChangedValuePage> GetComparisonAsync(
        Guid siteId, ComparisonQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/comparison", null, query, ApiJsonContext.Default.ChangedValuePage, cancellationToken);

    public Task<Journeys> GetJourneysAsync(
        Guid siteId, JourneysQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/journeys", null, query, ApiJsonContext.Default.Journeys, cancellationToken);

    public Task<Attribution> GetAttributionAsync(
        Guid siteId, AttributionQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/attribution", null, query, ApiJsonContext.Default.Attribution, cancellationToken);

    public Task<Realtime> GetRealtimeAsync(
        Guid siteId, ReportQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/realtime", null, query, ApiJsonContext.Default.Realtime, cancellationToken);

    public Task<ValuePage> GetListAsync(
        Guid siteId, string kind, ListQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/lists/{Uri.EscapeDataString(kind)}", null, query, ApiJsonContext.Default.ValuePage, cancellationToken);

    public Task<NamedValueList> FindValuesAsync(
        Guid siteId, ValuesQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/values", null, query, ApiJsonContext.Default.NamedValueList, cancellationToken);
}
