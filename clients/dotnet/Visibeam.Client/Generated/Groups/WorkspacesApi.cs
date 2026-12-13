namespace Visibeam.Client;

public sealed class WorkspacesApi
{
    private readonly ApiConnection _connection;

    internal WorkspacesApi(ApiConnection connection) => _connection = connection;

    public Task<KeyDetails> GetMeAsync(
        CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, "me", null, null, ApiJsonContext.Default.KeyDetails, cancellationToken);

    public Task<WorkspaceList> ListWorkspacesAsync(
        CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, "workspaces", null, null, ApiJsonContext.Default.WorkspaceList, cancellationToken);

    public Task<WorkspaceDetails> GetWorkspaceAsync(
        Guid workspaceId, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"workspaces/{workspaceId}", null, null, ApiJsonContext.Default.WorkspaceDetails, cancellationToken);
}
