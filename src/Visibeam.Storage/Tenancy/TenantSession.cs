using Npgsql;
using Visibeam.Storage.Configuration;

namespace Visibeam.Storage.Tenancy;

public sealed class TenantSession : IAsyncDisposable
{
    private readonly DatabaseSession _session;

    internal TenantSession(DatabaseSession session, WorkspaceAccess access)
    {
        _session = session;
        Access = access;
    }

    public WorkspaceAccess Access { get; }

    public ConfigurationContext Configuration => _session.Context;

    public void RefuseShares()
    {
        if (Access.Share is not null)
        {
            throw new NotSharedException();
        }
    }

    public NpgsqlCommand Command(string sql) => new(sql, _session.Connection, _session.Transaction);

    public Task CommitAsync(CancellationToken cancellationToken) => _session.CommitAsync(cancellationToken);

    internal async Task ElsewhereAsync(Guid? workspaceId, Action<ConfigurationContext> write, CancellationToken cancellationToken)
    {
        await _session.WriteInAsync(workspaceId, write, cancellationToken);
        await _session.EnterScopeAsync(Access.WorkspaceId, cancellationToken);
    }

    public ValueTask DisposeAsync() => _session.DisposeAsync();
}
