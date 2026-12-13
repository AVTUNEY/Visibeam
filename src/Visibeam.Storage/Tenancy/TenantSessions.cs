namespace Visibeam.Storage.Tenancy;

public sealed class TenantSessions(WebDataSource database)
{
    public async Task<TenantSession> OpenAsync(WorkspaceAccess access, CancellationToken cancellationToken)
    {
        var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        try
        {
            if (!await session.EnterAsync(access, cancellationToken))
            {
                throw new AccessChangedException();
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
