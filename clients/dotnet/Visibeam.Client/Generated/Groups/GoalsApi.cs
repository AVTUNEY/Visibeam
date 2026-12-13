using System.Net.Http.Json;

namespace Visibeam.Client;

public sealed class GoalsApi
{
    private readonly ApiConnection _connection;

    internal GoalsApi(ApiConnection connection) => _connection = connection;

    public Task<GoalList> ListGoalsAsync(
        Guid siteId, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/goals", null, null, ApiJsonContext.Default.GoalList, cancellationToken);

    public Task<Goal> CreateGoalAsync(
        Guid siteId, GoalDraft draft, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Post, $"sites/{siteId}/goals", JsonContent.Create(draft, ApiJsonContext.Default.GoalDraft), null, ApiJsonContext.Default.Goal, cancellationToken);

    public Task<Goal> GetGoalAsync(
        Guid siteId, Guid goalId, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/goals/{goalId}", null, null, ApiJsonContext.Default.Goal, cancellationToken);

    public Task<Goal> ChangeGoalAsync(
        Guid siteId, Guid goalId, GoalDraft draft, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Put, $"sites/{siteId}/goals/{goalId}", JsonContent.Create(draft, ApiJsonContext.Default.GoalDraft), null, ApiJsonContext.Default.Goal, cancellationToken);

    public Task DeleteGoalAsync(
        Guid siteId, Guid goalId, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Delete, $"sites/{siteId}/goals/{goalId}", null, null, cancellationToken);

    public Task<GoalComparison> GetGoalNumbersAsync(
        Guid siteId, Guid goalId, ReportQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/goals/{goalId}/numbers", null, query, ApiJsonContext.Default.GoalComparison, cancellationToken);

    public Task<ConversionSeries> GetGoalSeriesAsync(
        Guid siteId, Guid goalId, GoalSeriesQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/goals/{goalId}/series", null, query, ApiJsonContext.Default.ConversionSeries, cancellationToken);

    public Task<GoalValueReport> GetGoalValuesAsync(
        Guid siteId, Guid goalId, GoalValuesQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/goals/{goalId}/values", null, query, ApiJsonContext.Default.GoalValueReport, cancellationToken);
}
