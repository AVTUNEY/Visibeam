using System.Net.Http.Json;

namespace Visibeam.Client;

public sealed class LinksPixelsApi
{
    private readonly ApiConnection _connection;

    internal LinksPixelsApi(ApiConnection connection) => _connection = connection;

    public Task<TrackedSiteList> ListLinksAsync(
        Guid workspaceId, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"workspaces/{workspaceId}/links", null, null, ApiJsonContext.Default.TrackedSiteList, cancellationToken);

    public Task<TrackedSite> CreateLinkAsync(
        Guid workspaceId, LinkDraft draft, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Post, $"workspaces/{workspaceId}/links", JsonContent.Create(draft, ApiJsonContext.Default.LinkDraft), null, ApiJsonContext.Default.TrackedSite, cancellationToken);

    public Task<TrackedSiteList> ListPixelsAsync(
        Guid workspaceId, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"workspaces/{workspaceId}/pixels", null, null, ApiJsonContext.Default.TrackedSiteList, cancellationToken);

    public Task<TrackedSite> CreatePixelAsync(
        Guid workspaceId, PixelDraft draft, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Post, $"workspaces/{workspaceId}/pixels", JsonContent.Create(draft, ApiJsonContext.Default.PixelDraft), null, ApiJsonContext.Default.TrackedSite, cancellationToken);

    public Task<TrackedSite> ChangeLinkAsync(
        Guid siteId, LinkDraft draft, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Put, $"sites/{siteId}/link", JsonContent.Create(draft, ApiJsonContext.Default.LinkDraft), null, ApiJsonContext.Default.TrackedSite, cancellationToken);

    public Task<TrackedSite> ChangePixelAsync(
        Guid siteId, PixelDraft draft, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Put, $"sites/{siteId}/pixel", JsonContent.Create(draft, ApiJsonContext.Default.PixelDraft), null, ApiJsonContext.Default.TrackedSite, cancellationToken);
}
