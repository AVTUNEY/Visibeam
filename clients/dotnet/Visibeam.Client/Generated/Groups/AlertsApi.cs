using System.Net.Http.Json;

namespace Visibeam.Client;

public sealed class AlertsApi
{
    private readonly ApiConnection _connection;

    internal AlertsApi(ApiConnection connection) => _connection = connection;

    public Task<FiredAlertList> ListAlertsAsync(
        Guid siteId, AlertsQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/alerts", null, query, ApiJsonContext.Default.FiredAlertList, cancellationToken);

    public Task<AlertRuleList> ListAlertRulesAsync(
        Guid siteId, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/alert-rules", null, null, ApiJsonContext.Default.AlertRuleList, cancellationToken);

    public Task<AlertRuleDetails> CreateAlertRuleAsync(
        Guid siteId, AlertRuleEdit draft, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Post, $"sites/{siteId}/alert-rules", JsonContent.Create(draft, ApiJsonContext.Default.AlertRuleEdit), null, ApiJsonContext.Default.AlertRuleDetails, cancellationToken);

    public Task<AlertTrial> TryAlertRuleAsync(
        Guid siteId, AlertRuleQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/alert-rules/trial", null, query, ApiJsonContext.Default.AlertTrial, cancellationToken);

    public Task<AlertRuleDetails> ChangeAlertRuleAsync(
        Guid siteId, Guid ruleId, AlertRuleEdit draft, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Put, $"sites/{siteId}/alert-rules/{ruleId}", JsonContent.Create(draft, ApiJsonContext.Default.AlertRuleEdit), null, ApiJsonContext.Default.AlertRuleDetails, cancellationToken);

    public Task DeleteAlertRuleAsync(
        Guid siteId, Guid ruleId, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Delete, $"sites/{siteId}/alert-rules/{ruleId}", null, null, cancellationToken);

    public Task<AlertRuleDetails> PauseAlertRuleAsync(
        Guid siteId, Guid ruleId, PauseState draft, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Put, $"sites/{siteId}/alert-rules/{ruleId}/pause", JsonContent.Create(draft, ApiJsonContext.Default.PauseState), null, ApiJsonContext.Default.AlertRuleDetails, cancellationToken);
}
