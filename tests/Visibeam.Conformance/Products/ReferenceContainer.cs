using Docker.DotNet;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using DotNet.Testcontainers.Images;
using Npgsql;
using Visibeam.Testing;

namespace Visibeam.Conformance.Products;

internal sealed class ReferenceContainer(string name, TestDatabase database) : IAsyncDisposable
{
    private const string Image = "visibeam-reference:3.5.1";
    private const string DockerHost = "host.docker.internal";
    private const string GeoFolder = "/geo/";
    private const string GeoFile = "GeoIP2-City-Test.mmdb";
    private const ushort Port = 3000;

    private IContainer? _container;

    public static string GeoDatabasePath => Path.Combine(AppContext.BaseDirectory, "fixtures", GeoFile);

    public Uri Address => new($"http://{_container!.Hostname}:{_container.GetMappedPublicPort(Port)}");

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await database.ExecuteAsync($"create database \"{name}\"");
        _container = new ContainerBuilder(Image)
            .WithImagePullPolicy(PullPolicy.Never)
            .WithPortBinding(Port, assignRandomHostPort: true)
            .WithExtraHost(DockerHost, "host-gateway")
            .WithEnvironment("DATABASE_URL", DatabaseUrl())
            .WithEnvironment("APP_SECRET", "conformance-secret")
            .WithEnvironment("DISABLE_TELEMETRY", "1")
            .WithEnvironment("DISABLE_UPDATES", "1")
            .WithEnvironment("GEOLITE_DB_PATH", GeoFolder + GeoFile)
            .WithResourceMapping(FilePath.Of(GeoDatabasePath), DirectoryPath.Of(GeoFolder))
            .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(static request => request.ForPort(Port).ForPath("/api/heartbeat")))
            .Build();
        try
        {
            await _container.StartAsync(cancellationToken);
        }
        catch (DockerImageNotFoundException exception)
        {
            throw new InvalidOperationException($"The image {Image} is missing. Build it once with scripts/build-reference-image.sh.", exception);
        }
    }

    public ValueTask DisposeAsync() => _container?.DisposeAsync() ?? ValueTask.CompletedTask;

    private string DatabaseUrl()
    {
        var server = new NpgsqlConnectionStringBuilder(database.Options.OwnerConnection);
        return $"postgresql://{server.Username}:{server.Password}@{DockerHost}:{server.Port}/{name}";
    }
}
