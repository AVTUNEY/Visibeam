using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using Visibeam.DataSeeder.Bulk;
using Visibeam.DataSeeder.Demo;
using Visibeam.Ingestion.Events;
using Visibeam.Storage;
using Visibeam.Storage.Migrations;

namespace Visibeam.DataSeeder;

internal sealed class SeederCommands(SeederSettings settings, TimeProvider clock, TextWriter output)
{
    public async Task<bool> BulkAsync(CancellationToken cancellationToken)
    {
        await new DatabaseMigrator(Database(settings.Database.OwnerConnection), NullLogger<DatabaseMigrator>.Instance).MigrateAsync(cancellationToken);
        await using var owner = NpgsqlDataSource.Create(settings.Database.OwnerConnection);
        return await new BulkSeeder(owner, clock, output).RunAsync(settings.Bulk(clock.GetUtcNow()), cancellationToken);
    }

    public async Task<bool> DemoAsync(CancellationToken cancellationToken)
    {
        await using var services = new ServiceCollection().AddCollectorStorage(Database(settings.Database.CollectorConnection)).BuildServiceProvider();
        await using var collector = NpgsqlDataSource.Create(settings.Database.CollectorConnection);
        var targets = await TargetsAsync(collector, cancellationToken);
        var seeder = new DemoSeeder(services.GetRequiredService<IEventStore>(), collector, clock, output);
        var isSeeded = await seeder.RunAsync(targets, settings.Demo(clock.GetUtcNow()), cancellationToken);
        if (!settings.Share)
        {
            return isSeeded;
        }

        await using var owner = NpgsqlDataSource.Create(Database(settings.Database.OwnerConnection).OwnerConnection);
        await new DemoMembership(owner, clock, output).GiveToOwnerAsync(targets[0].WorkspaceId, cancellationToken);
        return true;
    }

    private async Task<IReadOnlyList<DemoTarget>> TargetsAsync(NpgsqlDataSource collector, CancellationToken cancellationToken)
    {
        if (settings.Sites is not null)
        {
            return await DemoTargets.ByIdAsync(settings.Sites, collector, cancellationToken);
        }

        if (settings.Workspace is null)
        {
            throw new SeederException("Name the target: --sites shop=<id>,product=<id>,magazine=<id> or --workspace <name>.");
        }

        await using var owner = NpgsqlDataSource.Create(Database(settings.Database.OwnerConnection).OwnerConnection);
        return await new DemoTargets(clock).ByWorkspaceAsync(settings.Workspace, settings.Create, owner, cancellationToken);
    }

    private DatabaseOptions Database(string requiredConnection) => string.IsNullOrEmpty(requiredConnection)
        ? throw new SeederException("A connection string is missing: set Database__OwnerConnection and Database__CollectorConnection, or --owner and --collector.")
        : settings.Database;
}
