using System.Net.Http.Json;

namespace Visibeam.Client;

public sealed class SharesApi
{
    private readonly ApiConnection _connection;

    internal SharesApi(ApiConnection connection) => _connection = connection;

    public Task<ShareLinkList> ListBoardSharesAsync(
        Guid workspaceId, Guid boardId, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"workspaces/{workspaceId}/boards/{boardId}/shares", null, null, ApiJsonContext.Default.ShareLinkList, cancellationToken);

    public Task<ShareLink> CreateBoardShareAsync(
        Guid workspaceId, Guid boardId, ShareLinkDraft draft, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Post, $"workspaces/{workspaceId}/boards/{boardId}/shares", JsonContent.Create(draft, ApiJsonContext.Default.ShareLinkDraft), null, ApiJsonContext.Default.ShareLink, cancellationToken);

    public Task<ShareLink> ChangeBoardShareAsync(
        Guid workspaceId, Guid boardId, Guid shareId, ShareLinkDraft draft, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Put, $"workspaces/{workspaceId}/boards/{boardId}/shares/{shareId}", JsonContent.Create(draft, ApiJsonContext.Default.ShareLinkDraft), null, ApiJsonContext.Default.ShareLink, cancellationToken);

    public Task DeleteBoardShareAsync(
        Guid workspaceId, Guid boardId, Guid shareId, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Delete, $"workspaces/{workspaceId}/boards/{boardId}/shares/{shareId}", null, null, cancellationToken);

    public Task<ShareLink> SwitchBoardShareAsync(
        Guid workspaceId, Guid boardId, Guid shareId, SwitchState draft, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Put, $"workspaces/{workspaceId}/boards/{boardId}/shares/{shareId}/switch", JsonContent.Create(draft, ApiJsonContext.Default.SwitchState), null, ApiJsonContext.Default.ShareLink, cancellationToken);

    public Task<ShareLinkList> ListSiteSharesAsync(
        Guid siteId, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/shares", null, null, ApiJsonContext.Default.ShareLinkList, cancellationToken);

    public Task<ShareLink> CreateSiteShareAsync(
        Guid siteId, ShareLinkDraft draft, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Post, $"sites/{siteId}/shares", JsonContent.Create(draft, ApiJsonContext.Default.ShareLinkDraft), null, ApiJsonContext.Default.ShareLink, cancellationToken);

    public Task<ShareLink> ChangeSiteShareAsync(
        Guid siteId, Guid shareId, ShareLinkDraft draft, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Put, $"sites/{siteId}/shares/{shareId}", JsonContent.Create(draft, ApiJsonContext.Default.ShareLinkDraft), null, ApiJsonContext.Default.ShareLink, cancellationToken);

    public Task DeleteSiteShareAsync(
        Guid siteId, Guid shareId, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Delete, $"sites/{siteId}/shares/{shareId}", null, null, cancellationToken);

    public Task<ShareLink> SwitchSiteShareAsync(
        Guid siteId, Guid shareId, SwitchState draft, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Put, $"sites/{siteId}/shares/{shareId}/switch", JsonContent.Create(draft, ApiJsonContext.Default.SwitchState), null, ApiJsonContext.Default.ShareLink, cancellationToken);
}
