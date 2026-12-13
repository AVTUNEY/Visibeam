using System.Net.Http.Json;

namespace Visibeam.Client;

public sealed class SchedulesApi
{
    private readonly ApiConnection _connection;

    internal SchedulesApi(ApiConnection connection) => _connection = connection;

    public Task<ScheduleList> ListSchedulesAsync(
        Guid siteId, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/schedules", null, null, ApiJsonContext.Default.ScheduleList, cancellationToken);

    public Task<ScheduleDetails> CreateScheduleAsync(
        Guid siteId, ScheduleEdit draft, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Post, $"sites/{siteId}/schedules", JsonContent.Create(draft, ApiJsonContext.Default.ScheduleEdit), null, ApiJsonContext.Default.ScheduleDetails, cancellationToken);

    public Task<ScheduleDeliveryList> ListDeliveriesAsync(
        Guid siteId, DeliveriesQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/schedules/deliveries", null, query, ApiJsonContext.Default.ScheduleDeliveryList, cancellationToken);

    public Task<ScheduleDetails> ChangeScheduleAsync(
        Guid siteId, Guid scheduleId, ScheduleEdit draft, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Put, $"sites/{siteId}/schedules/{scheduleId}", JsonContent.Create(draft, ApiJsonContext.Default.ScheduleEdit), null, ApiJsonContext.Default.ScheduleDetails, cancellationToken);

    public Task DeleteScheduleAsync(
        Guid siteId, Guid scheduleId, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Delete, $"sites/{siteId}/schedules/{scheduleId}", null, null, cancellationToken);

    public Task<ScheduleDetails> PauseScheduleAsync(
        Guid siteId, Guid scheduleId, PauseState draft, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Put, $"sites/{siteId}/schedules/{scheduleId}/pause", JsonContent.Create(draft, ApiJsonContext.Default.PauseState), null, ApiJsonContext.Default.ScheduleDetails, cancellationToken);

    public Task SendScheduleAsync(
        Guid siteId, Guid scheduleId, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Post, $"sites/{siteId}/schedules/{scheduleId}/send", null, null, cancellationToken);
}
