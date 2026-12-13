using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using Testcontainers.PostgreSql;
using Visibeam.Domain.Accounts;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage;
using Visibeam.Storage.Accounts;
using Visibeam.Storage.Events;
using Visibeam.Storage.Migrations;
using Visibeam.Storage.Sites;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Testing;

public sealed class TestDatabase : IAsyncLifetime
{
    private const string Image = "postgres:17";

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder(Image).WithDatabase("visibeam").Build();

    public DatabaseOptions Options { get; private set; } = null!;

    public NpgsqlDataSource Owner { get; private set; } = null!;

    public WebDataSource Web { get; private set; } = null!;

    public CollectorDataSource Collector { get; private set; } = null!;

    public TenantSessions Sessions { get; private set; } = null!;

    public WorkspaceDirectory Workspaces { get; private set; } = null!;

    public SiteService Sites { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();
        var owner = _container.GetConnectionString();
        Options = new DatabaseOptions
        {
            OwnerConnection = owner,
            WebConnection = As(owner, "visibeam_web"),
            CollectorConnection = As(owner, "visibeam_collector"),
        };
        await MigrateAsync();
        Owner = NpgsqlDataSource.Create(owner);
        Web = new(Options);
        Collector = new(Options);
        Sessions = new(Web);
        Workspaces = new(Web);
        Sites = new(Sessions, new(), TimeProvider.System);
    }

    public Task MigrateAsync() => new DatabaseMigrator(Options, NullLogger<DatabaseMigrator>.Instance).MigrateAsync(CancellationToken.None);

    public async Task<TestTenant> CreateTenantAsync(string name = "Tenant")
    {
        var workspaceId = Guid.CreateVersion7();
        var personId = Guid.CreateVersion7();
        var siteId = Guid.CreateVersion7();
        var slug = $"{name.ToLowerInvariant()}-{workspaceId:N}";
        await ExecuteAsync($"insert into people (id, email, display_name, password_hash, created_at) values ('{personId}', '{slug}', 'Test', 'x', now())");
        await ExecuteAsync($"insert into workspaces (id, name, slug, created_at) values ('{workspaceId}', '{name}', '{slug}', now())");
        await ExecuteAsync($"insert into memberships (workspace_id, person_id, role, created_at) values ('{workspaceId}', '{personId}', 4, now())");
        await ExecuteAsync($"insert into sites (id, workspace_id, name, domain, created_at) values ('{siteId}', '{workspaceId}', 'Shop', 'shop.example', now())");
        var access = await Workspaces.FindAsync(personId, slug, CancellationToken.None);
        return new(access!, personId, siteId);
    }

    public async Task<Guid> AddPersonAsync(string name = "Test", InstallationRole role = InstallationRole.Standard)
    {
        var personId = Guid.CreateVersion7();
        await ExecuteAsync(
            $"insert into people (id, email, display_name, password_hash, role, created_at) values ('{personId}', '{personId:N}@example.test', '{name}', 'x', {(int)role}, now())");
        return personId;
    }

    public async Task<WorkspaceAccess> JoinAsync(TestTenant tenant, Guid personId, WorkspaceRole role)
    {
        await ExecuteAsync(
            $"insert into memberships (workspace_id, person_id, role, created_at) values ('{tenant.Access.WorkspaceId}', '{personId}', {(int)role}, now())");
        return (await Workspaces.FindAsync(personId, tenant.Access.Slug, CancellationToken.None))!;
    }

    public async Task<WorkspaceAccess> JoinAsync(TestTenant tenant, WorkspaceRole role) =>
        await JoinAsync(tenant, await AddPersonAsync($"{role}"), role);

    public async Task<T> ScalarAsync<T>(string sql)
    {
        await using var command = Owner.CreateCommand(sql);
        return (T)(await command.ExecuteScalarAsync())!;
    }

    public async Task ExecuteAsync(string sql)
    {
        await using var command = Owner.CreateCommand(sql);
        await command.ExecuteNonQueryAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await Web.DisposeAsync();
        await Collector.DisposeAsync();
        await Owner.DisposeAsync();
        await _container.DisposeAsync();
    }

    private static string As(string connectionString, string role) =>
        new NpgsqlConnectionStringBuilder(connectionString) { Username = role, Password = $"{role}-secret" }.ConnectionString;
}
