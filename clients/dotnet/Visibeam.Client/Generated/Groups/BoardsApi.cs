using System.Net.Http.Json;

namespace Visibeam.Client;

public sealed class BoardsApi
{
    private readonly ApiConnection _connection;

    internal BoardsApi(ApiConnection connection) => _connection = connection;

    public Task<BoardList> ListBoardsAsync(
        Guid workspaceId, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"workspaces/{workspaceId}/boards", null, null, ApiJsonContext.Default.BoardList, cancellationToken);

    public Task<BoardDetails> CreateBoardAsync(
        Guid workspaceId, NewBoard draft, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Post, $"workspaces/{workspaceId}/boards", JsonContent.Create(draft, ApiJsonContext.Default.NewBoard), null, ApiJsonContext.Default.BoardDetails, cancellationToken);

    public Task<BoardDetails> GetBoardAsync(
        Guid workspaceId, Guid boardId, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"workspaces/{workspaceId}/boards/{boardId}", null, null, ApiJsonContext.Default.BoardDetails, cancellationToken);

    public Task<BoardDetails> ChangeBoardAsync(
        Guid workspaceId, Guid boardId, BoardEdit draft, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Put, $"workspaces/{workspaceId}/boards/{boardId}", JsonContent.Create(draft, ApiJsonContext.Default.BoardEdit), null, ApiJsonContext.Default.BoardDetails, cancellationToken);

    public Task DeleteBoardAsync(
        Guid workspaceId, Guid boardId, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Delete, $"workspaces/{workspaceId}/boards/{boardId}", null, null, cancellationToken);

    public Task<BoardDetails> CopyBoardAsync(
        Guid workspaceId, Guid boardId, CopyName draft, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Post, $"workspaces/{workspaceId}/boards/{boardId}/copy", JsonContent.Create(draft, ApiJsonContext.Default.CopyName), null, ApiJsonContext.Default.BoardDetails, cancellationToken);

    public Task<BoardDetails> GetDashboardAsync(
        Guid workspaceId, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"workspaces/{workspaceId}/dashboard", null, null, ApiJsonContext.Default.BoardDetails, cancellationToken);

    public Task<BoardDetails> ChangeDashboardAsync(
        Guid workspaceId, DashboardEdit draft, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Put, $"workspaces/{workspaceId}/dashboard", JsonContent.Create(draft, ApiJsonContext.Default.DashboardEdit), null, ApiJsonContext.Default.BoardDetails, cancellationToken);
}
