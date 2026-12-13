using Npgsql;
using Visibeam.Storage.Migrations;
using Visibeam.Testing;

namespace Visibeam.Storage.Tests.Migrations;

public sealed class PlainOwnerTests(TestDatabase database)
{
    private const string Name = "plain_owner";

    private static readonly Guid _person = Guid.NewGuid();
    private static readonly Guid _source = Guid.NewGuid();
    private static readonly Guid _receiver = Guid.NewGuid();
    private static readonly Guid _site = Guid.NewGuid();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Functions_WorkForAnOwnerWhoIsBoundByRowSecurity()
    {
        await database.ExecuteAsync($"create role {Name} login password '{Name}'");
        await database.ExecuteAsync($"create database {Name} owner {Name}");
        await using var administrator = Connect(database.Options.OwnerConnection, null);
        await ExecuteAsync(administrator, $"alter schema public owner to {Name}");
        await using (var owner = Connect(database.Options.OwnerConnection, Name))
        {
            foreach (var script in MigrationScript.All())
            {
                await ExecuteAsync(owner, script.Sql);
            }
        }

        await FillAsync(administrator);
        await using var web = Connect(database.Options.WebConnection, null);

        Assert.Equal(2L, await ScalarAsync(web, null, $"select count(*) from administered_workspaces('{_person}')"));
        Assert.Equal(_source, await ScalarAsync(web, null, "select find_invitation('\\x01')"));
        Assert.Equal((short)2, await ScalarAsync(web, null, "select role from find_api_key('\\x02', now())"));
        Assert.Equal(1L, await ScalarAsync(administrator, null, "select count(*) from api_keys where last_used_at is not null"));
        Assert.Equal(true, await ScalarAsync(web, _source, $"select begin_site_move('{_site}', '{_receiver}', now())"));
        Assert.Equal(1L, await ScalarAsync(web, null, "select count(*) from sites_to_move()"));
        foreach (var part in new[] { "events", "sessions", "event_receipts" })
        {
            Assert.IsType<DBNull>(await ScalarAsync(web, _receiver, $"select move_site_piece('{_site}', '{part}', null, 100)"));
        }

        foreach (var table in new[] { "sites", "annotations", "events", "sessions", "visits", "event_receipts" })
        {
            Assert.Equal(1L, await ScalarAsync(administrator, null, $"select count(*) from {table} where workspace_id = '{_receiver}'"));
        }

        await CheckPlansAsync(administrator, web);
        await ExecuteAsync(administrator, $"update workspaces set deleted_at = now() where id = '{_receiver}'");
        Assert.Equal(_receiver, await ScalarAsync(web, null, "select workspaces_to_remove()"));
    }

    private async Task CheckPlansAsync(NpgsqlDataSource administrator, NpgsqlDataSource web)
    {
        await ExecuteAsync(administrator, $"update sites set moved_from = null, kept_days = 30 where id = '{_site}'");
        Assert.Equal(1L, await ScalarAsync(web, null, "select count(*) from sites_to_trim(now())"));
        Assert.IsType<DBNull>(await ScalarAsync(web, null, "select drop_expired_month(now() + interval '20 days')"));
        Assert.Matches("_[0-9]{4}_[0-9]{2}$", (string?)await ScalarAsync(web, null, "select drop_expired_month(now() + interval '3 months')"));
        await using var collector = Connect(database.Options.CollectorConnection, null);
        Assert.Equal(_receiver, await ScalarAsync(collector, null, "select workspaces_over_quota(now())"));
        Assert.Equal(_receiver, await ScalarAsync(web, null, "select workspace_id from usage_to_notify(now())"));
        Assert.Equal(_receiver, await ScalarAsync(web, null, "select find_domain('stats.example')"));
    }

    private static async Task FillAsync(NpgsqlDataSource administrator)
    {
        foreach (var sql in new[]
        {
            $"insert into people (id, email, display_name, password_hash, created_at, role) values ('{_person}', 'a', 'a', 'x', now(), 3)",
            $"insert into workspaces (id, name, slug, created_at) values ('{_source}', 'a', 'a', now()), ('{_receiver}', 'b', 'b', now())",
            $"insert into sites (id, workspace_id, name, domain, created_at) values ('{_site}', '{_source}', 'a', 'a', now())",
            $"insert into invitations (id, workspace_id, code_hash, role, created_by, created_at) values (gen_random_uuid(), '{_source}', '\\x01', 2, '{_person}', now())",
            $"insert into memberships (workspace_id, person_id, role, created_at) values ('{_source}', '{_person}', 4, now())",
            $"insert into api_keys (id, person_id, name, key_hash, hint, may_change, created_at) values ('{_site}', '{_person}', 'a', '\\x02', 'a', true, now())",
            $"insert into api_key_workspaces (key_id, workspace_id) values ('{_site}', '{_source}')",
            $"insert into annotations (id, workspace_id, site_id, occurred_at, is_all_day, note, created_at, updated_at) values (gen_random_uuid(), '{_source}', '{_site}', now(), true, 'x', now(), now())",
            "select ensure_event_partitions(now()::date)",
            $"insert into events (id, workspace_id, site_id, session_id, visit_id, occurred_at, kind, channel, path) values (gen_random_uuid(), '{_source}', '{_site}', '{_site}', '{_site}', now(), 1, 1, '/')",
            $"insert into sessions (id, workspace_id, site_id, first_seen_at, last_seen_at) values ('{_site}', '{_source}', '{_site}', now(), now())",
            $"insert into visits (id, workspace_id, site_id, session_id, started_at, ended_at, views, custom_events) values ('{_site}', '{_source}', '{_site}', '{_site}', now(), now(), 1, 0)",
            $"insert into plans values ('small', 1, true, false, 5, 0, null, null, null, '{{}}', 0, 0)",
            $"insert into workspace_billing (workspace_id, plan, plan_since, state, changed_at) values ('{_receiver}', 'small', now(), 1, now())",
            $"insert into event_usage (workspace_id, day, slot, events) values ('{_receiver}', (now() at time zone 'UTC')::date, 0, 5)",
            $"insert into workspace_brands (workspace_id, version, domain, domain_token, domain_verified_at, uses_domain, changed_at) values ('{_receiver}', gen_random_uuid(), 'stats.example', 'x', now(), false, now())",
            $"insert into event_receipts (workspace_id, site_id, event_id, received_at) values ('{_source}', '{_site}', '{_site}', now())",
        })
        {
            await ExecuteAsync(administrator, sql);
        }
    }

    private static NpgsqlDataSource Connect(string connection, string? role)
    {
        var builder = new NpgsqlConnectionStringBuilder(connection) { Database = Name };
        if (role is not null)
        {
            (builder.Username, builder.Password) = (role, role);
        }

        return NpgsqlDataSource.Create(builder.ConnectionString);
    }

    private static async Task ExecuteAsync(NpgsqlDataSource source, string sql)
    {
        await using var command = source.CreateCommand(sql);
        await command.ExecuteNonQueryAsync(Token);
    }

    private static async Task<object?> ScalarAsync(NpgsqlDataSource source, Guid? workspace, string sql)
    {
        await using var connection = await source.OpenConnectionAsync(Token);
        await using var transaction = await connection.BeginTransactionAsync(Token);
        await using var scope = new NpgsqlCommand($"select set_config('app.workspace_id', '{workspace}', true)", connection, transaction);
        await scope.ExecuteNonQueryAsync(Token);
        await using var command = new NpgsqlCommand(sql, connection, transaction);
        var value = await command.ExecuteScalarAsync(Token);
        await transaction.CommitAsync(Token);
        return value;
    }
}
