namespace Visibeam.Storage.Tenancy;

public sealed class TenantSessions(WebDataSource database)
{
    public async Task<TenantSession> OpenAsync(WorkspaceAccess access, CancellationToken cancellationToken)
    {
        var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        try
        {
            if (access.PersonId is { } personId)
            {
                await session.OpenWorkspaceAsync(access.WorkspaceId, personId, access.Role, cancellationToken);
            }
            else
            {
                await session.SetScopeAsync(DatabaseScopes.Workspace, access.WorkspaceId, cancellationToken);
            }

            return new(session, access);
        }
        catch
        {
            await session.DisposeAsync();
            throw;
        }
    }
}
