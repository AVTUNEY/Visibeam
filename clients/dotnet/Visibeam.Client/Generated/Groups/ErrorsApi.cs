using System.Net.Http.Json;

namespace Visibeam.Client;

public sealed class ErrorsApi
{
    private readonly ApiConnection _connection;

    internal ErrorsApi(ApiConnection connection) => _connection = connection;

    public Task<ErrorTotalsComparison> GetErrorTotalsAsync(
        Guid siteId, ErrorTotalsQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/errors", null, query, ApiJsonContext.Default.ErrorTotalsComparison, cancellationToken);

    public Task<ErrorSeries> GetErrorSeriesAsync(
        Guid siteId, ErrorSeriesQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/errors/series", null, query, ApiJsonContext.Default.ErrorSeries, cancellationToken);

    public Task<ErrorValueReport> GetErrorValuesAsync(
        Guid siteId, ErrorValuesQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/errors/values", null, query, ApiJsonContext.Default.ErrorValueReport, cancellationToken);

    public Task<IssuePage> ListIssuesAsync(
        Guid siteId, IssuesQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/errors/issues", null, query, ApiJsonContext.Default.IssuePage, cancellationToken);

    public Task<OccurrencePage> ListOccurrencesAsync(
        Guid siteId, OccurrencesQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/errors/occurrences", null, query, ApiJsonContext.Default.OccurrencePage, cancellationToken);

    public Task<Occurrence> GetOccurrenceAsync(
        Guid siteId, Guid occurrenceId, ReportQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/reports/errors/occurrences/{occurrenceId}", null, query, ApiJsonContext.Default.Occurrence, cancellationToken);

    public Task<Issue> GetIssueAsync(
        Guid siteId, Guid issueId, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/issues/{issueId}", null, null, ApiJsonContext.Default.Issue, cancellationToken);

    public Task<Issue> ChangeIssueStatusAsync(
        Guid siteId, Guid issueId, IssueStatusDraft draft, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Put, $"sites/{siteId}/issues/{issueId}/status", JsonContent.Create(draft, ApiJsonContext.Default.IssueStatusDraft), null, ApiJsonContext.Default.Issue, cancellationToken);
}
