using Visibeam.Testing;

namespace Visibeam.Storage.Tests.Migrations;

public sealed class DatabaseMigratorTests(TestDatabase database)
{
    [Fact]
    public async Task Migrate_CanRunAgainAndInParallel()
    {
        var before = await database.ScalarAsync<long>("select count(*) from schema_migrations");

        await Task.WhenAll(database.MigrateAsync(), database.MigrateAsync());

        Assert.Equal(before, await database.ScalarAsync<long>("select count(*) from schema_migrations"));
    }
}
