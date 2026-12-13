using Npgsql;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Erasing;

internal sealed class ErasurePiece(TenantSession session, ErasureTarget target, CancellationToken cancellationToken)
{
    private const string Lock =
        """
        select true from sites
        where id = $1 and reset_requested_at is not distinct from $2 and deleted_at is not distinct from $3
        for no key update
        """;

    public ErasureTarget Target => target;

    public async Task<bool> TryLockAsync()
    {
        await using var command = session.Command(Lock);
        command.Parameters.Add(new() { Value = target.SiteId });
        command.Parameters.Add(new NpgsqlParameter<DateTime?> { TypedValue = target.ResetRequestedAt });
        command.Parameters.Add(new NpgsqlParameter<DateTime?> { TypedValue = target.DeletedAt });
        return await command.ExecuteScalarAsync(cancellationToken) is true;
    }

    public async Task LockTablesAsync(string sql)
    {
        await using var command = session.Command(sql);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<int> ExecuteAsync(string sql, params object[] values)
    {
        await using var command = Command(sql, values);
        return await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<DateTime?> MomentAsync(string sql, params object[] values)
    {
        await using var command = Command(sql, values);
        return await command.ExecuteScalarAsync(cancellationToken) as DateTime?;
    }

    public async Task<Guid[]> IdsAsync(string sql, params object[] values)
    {
        await using var command = Command(sql, values);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var ids = new List<Guid>();
        while (await reader.ReadAsync(cancellationToken))
        {
            ids.Add(reader.GetGuid(0));
        }

        return [.. ids];
    }

    private NpgsqlCommand Command(string sql, object[] values)
    {
        var command = session.Command(sql);
        command.Parameters.Add(new() { Value = target.SiteId });
        command.Parameters.Add(new() { Value = target.Until });
        foreach (var value in values)
        {
            command.Parameters.Add(new() { Value = value });
        }

        return command;
    }
}
