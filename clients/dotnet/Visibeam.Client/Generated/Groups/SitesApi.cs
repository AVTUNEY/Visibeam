using System.Net.Http.Json;

namespace Visibeam.Client;

public sealed class SitesApi
{
    private readonly ApiConnection _connection;

    internal SitesApi(ApiConnection connection) => _connection = connection;

    public Task<TrackedSiteList> ListSitesAsync(
        Guid workspaceId, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"workspaces/{workspaceId}/sites", null, null, ApiJsonContext.Default.TrackedSiteList, cancellationToken);

    public Task<TrackedSite> CreateSiteAsync(
        Guid workspaceId, SiteDraft draft, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Post, $"workspaces/{workspaceId}/sites", JsonContent.Create(draft, ApiJsonContext.Default.SiteDraft), null, ApiJsonContext.Default.TrackedSite, cancellationToken);

    public Task<SiteVisitorsList> GetSiteVisitorsAsync(
        Guid workspaceId, SiteVisitorsQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"workspaces/{workspaceId}/sites/visitors", null, query, ApiJsonContext.Default.SiteVisitorsList, cancellationToken);

    public Task<TrackedSite> GetSiteAsync(
        Guid siteId, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}", null, null, ApiJsonContext.Default.TrackedSite, cancellationToken);

    public Task<TrackedSite> ChangeSiteAsync(
        Guid siteId, SiteDraft draft, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Put, $"sites/{siteId}", JsonContent.Create(draft, ApiJsonContext.Default.SiteDraft), null, ApiJsonContext.Default.TrackedSite, cancellationToken);

    public Task DeleteSiteAsync(
        Guid siteId, DeleteSiteQuery query, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Delete, $"sites/{siteId}", null, query, cancellationToken);

    public Task ResetSiteAsync(
        Guid siteId, NameConfirmation draft, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Post, $"sites/{siteId}/reset", JsonContent.Create(draft, ApiJsonContext.Default.NameConfirmation), null, cancellationToken);

    public Task<SiteActivity> GetActivityAsync(
        Guid siteId, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/activity", null, null, ApiJsonContext.Default.SiteActivity, cancellationToken);
}
