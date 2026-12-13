namespace Visibeam.Client;

public sealed class VitalsApi
{
    private readonly ApiConnection _connection;

    internal VitalsApi(ApiConnection connection) => _connection = connection;

    public Task<VitalListComparison> GetVitalsAsync(
        Guid siteId, ReportQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/vitals", null, query, ApiJsonContext.Default.VitalListComparison, cancellationToken);

    public Task<VitalSeries> GetVitalSeriesAsync(
        Guid siteId, VitalSeriesQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/vitals/series", null, query, ApiJsonContext.Default.VitalSeries, cancellationToken);

    public Task<VitalValueReport> GetVitalValuesAsync(
        Guid siteId, VitalValuesQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/vitals/values", null, query, ApiJsonContext.Default.VitalValueReport, cancellationToken);
}
