using Npgsql;
using Visibeam.Storage.Accounts;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Load.Reports;

internal sealed class BenchmarkAccess(NpgsqlDataSource owner, WebDataSource web) : IAsyncDisposable
{
    private const string UnusablePassword = "none";

    private readonly Guid _personId = Guid.CreateVersion7();

    public async Task<WorkspaceAccess> OpenAsync(Guid siteId, CancellationToken cancellationToken)
    {
        await ExecuteAsync(
            "insert into people (id, email, display_name, password_hash, created_at) values ($1, $1::text, 'Benchmark', $2, now())",
            cancellationToken,
            _personId,
            UnusablePassword);
        await ExecuteAsync(
            "insert into memberships (workspace_id, person_id, role, created_at) select workspace_id, $1, 1, now() from sites where id = $2",
            cancellationToken,
            _personId,
            siteId);
        return (await new WorkspaceDirectory(web).ForPersonAsync(_personId, cancellationToken))[0];
    }

    public async ValueTask DisposeAsync() => await ExecuteAsync("delete from people where id = $1", CancellationToken.None, _personId);

    private async Task ExecuteAsync(string sql, CancellationToken cancellationToken, params object[] values)
    {
        await using var command = owner.CreateCommand(sql);
        foreach (var value in values)
        {
            command.Parameters.Add(new() { Value = value });
        }

        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
