using Microsoft.EntityFrameworkCore;
using Npgsql;
using Visibeam.Storage.Configuration;

namespace Visibeam.Storage.Tenancy;

public sealed class WebDataSource(DatabaseOptions options) : IAsyncDisposable
{
    private const string ApplicationName = "web";
    private const string StatementLimit = "-c statement_timeout=30s";

    internal NpgsqlDataSource Source { get; } =
        new NpgsqlDataSourceBuilder(new NpgsqlConnectionStringBuilder(options.WebConnection) { ApplicationName = ApplicationName, Options = StatementLimit }.ConnectionString).Build();

    public async Task<bool> IsReachableAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var command = Source.CreateCommand("select 1");
            await command.ExecuteScalarAsync(cancellationToken);
            return true;
        }
        catch (NpgsqlException)
        {
            return false;
        }
    }

    public ValueTask DisposeAsync() => Source.DisposeAsync();

    internal static ConfigurationContext Context(NpgsqlConnection connection, NpgsqlTransaction transaction)
    {
        var context = new ConfigurationContext(new DbContextOptionsBuilder<ConfigurationContext>().UseNpgsql(connection).Options);
        context.Database.UseTransaction(transaction);
        return context;
    }
}
