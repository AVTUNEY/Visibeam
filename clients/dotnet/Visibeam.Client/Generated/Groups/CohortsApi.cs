using System.Net.Http.Json;

namespace Visibeam.Client;

public sealed class CohortsApi
{
    private readonly ApiConnection _connection;

    internal CohortsApi(ApiConnection connection) => _connection = connection;

    public Task<CohortList> ListCohortsAsync(
        Guid siteId, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/cohorts", null, null, ApiJsonContext.Default.CohortList, cancellationToken);

    public Task<Cohort> CreateCohortAsync(
        Guid siteId, CohortDraft draft, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Post, $"sites/{siteId}/cohorts", JsonContent.Create(draft, ApiJsonContext.Default.CohortDraft), null, ApiJsonContext.Default.Cohort, cancellationToken);

    public Task<Cohort> GetCohortAsync(
        Guid siteId, Guid cohortId, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/cohorts/{cohortId}", null, null, ApiJsonContext.Default.Cohort, cancellationToken);

    public Task<Cohort> ChangeCohortAsync(
        Guid siteId, Guid cohortId, CohortDraft draft, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Put, $"sites/{siteId}/cohorts/{cohortId}", JsonContent.Create(draft, ApiJsonContext.Default.CohortDraft), null, ApiJsonContext.Default.Cohort, cancellationToken);

    public Task DeleteCohortAsync(
        Guid siteId, Guid cohortId, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Delete, $"sites/{siteId}/cohorts/{cohortId}", null, null, cancellationToken);
}
