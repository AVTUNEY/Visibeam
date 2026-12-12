using Npgsql;

namespace Visibeam.DataSeeder.Demo;

internal sealed class DemoMembership(NpgsqlDataSource owner, TimeProvider clock, TextWriter output)
{
    private const string AddOwner =
        """
        insert into memberships (workspace_id, person_id, role, created_at)
        select $1, memberships.person_id, memberships.role, now()
        from memberships where memberships.role = 4
        order by memberships.created_at limit 1
        on conflict do nothing
        """;

    private static readonly TimeSpan _interval = TimeSpan.FromSeconds(1);

    public async Task GiveToOwnerAsync(Guid workspaceId, CancellationToken cancellationToken)
    {
        await output.WriteLineAsync("Waiting for the owner to finish the set-up page.");
        while (!await HasOwnerAsync(cancellationToken))
        {
            await Task.Delay(_interval, clock, cancellationToken);
        }

        await using var command = owner.CreateCommand(AddOwner);
        command.Parameters.Add(new() { Value = workspaceId });
        await command.ExecuteNonQueryAsync(cancellationToken);
        await output.WriteLineAsync("The owner can now open the demo workspace.");
    }

    private async Task<bool> HasOwnerAsync(CancellationToken cancellationToken)
    {
        await using var command = owner.CreateCommand("select exists (select from installation where completed_at is not null)");
        return (bool)(await command.ExecuteScalarAsync(cancellationToken))!;
    }
}
