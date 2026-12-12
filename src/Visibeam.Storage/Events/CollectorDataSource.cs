using Npgsql;

namespace Visibeam.Storage.Events;

public sealed class CollectorDataSource(DatabaseOptions options) : IAsyncDisposable
{
    private const int ConnectTimeoutSeconds = 5;
    private const int CommandTimeoutSeconds = 15;
    private const string ApplicationName = "collector";

    internal NpgsqlDataSource Source { get; } = new NpgsqlDataSourceBuilder(Settings(options)).Build();

    public ValueTask DisposeAsync() => Source.DisposeAsync();

    private static string Settings(DatabaseOptions options) => new NpgsqlConnectionStringBuilder(options.CollectorConnection)
    {
        NoResetOnClose = true,
        Timeout = ConnectTimeoutSeconds,
        CommandTimeout = CommandTimeoutSeconds,
        ApplicationName = ApplicationName,
    }.ConnectionString;
}
