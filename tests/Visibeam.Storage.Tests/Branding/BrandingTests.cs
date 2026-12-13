using Npgsql;
using Visibeam.Domain.Branding;
using Visibeam.Domain.Plans;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Branding;
using Visibeam.Testing;

namespace Visibeam.Storage.Tests.Branding;

public sealed class BrandingTests(TestDatabase database)
{
    private static readonly byte[] _logo = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAABgAAAAQCAIAAACDRijCAAAAGUlEQVR4nGNgKHxMHTRq0KhBowaNGkQZAgBkJv4Q0qEFZQAAAABJRU5ErkJggg==");

    private readonly KnownRecords _records = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private BrandingService Service => new(database.Sessions, _records, TimeProvider.System);

    private WorkspaceBrands Brands => new(database.Web, database.Sessions);

    [Fact]
    public async Task Brand_IsFoundByEveryOneWhoShowsTheWorkspace()
    {
        var (tenant, plain) = (await database.CreateTenantAsync("Acme"), await database.CreateTenantAsync());
        Assert.Null(await Brands.OfAsync(tenant.Access.WorkspaceId, Token));

        Assert.Equal(BrandProblem.None, await Service.ChangeLogoAsync(tenant.Access, _logo, Token));
        var first = (await Brands.OfAsync(tenant.Access.WorkspaceId, Token))!;
        Assert.Equal(BrandProblem.None, await Service.ChangeAccentAsync(tenant.Access, "#FFE600", Token));
        var brand = (await Brands.OfAsync(tenant.Access.WorkspaceId, Token))!;

        Assert.Equal(("Acme", true, null), (brand.Name, brand.HasLogo, brand.Domain));
        Assert.Equal(AccentShades.From(new(255, 230, 0)), brand.Accent);
        Assert.NotEqual(first.Version, brand.Version);
        Assert.Equal(_logo, (await Brands.LogoAsync(brand.Version, Token))!.Content);
        Assert.Null(await Brands.LogoAsync(first.Version, Token));
        Assert.Equal(brand, await Brands.ForVersionAsync(brand.Version, Token));
        Assert.Null(await Brands.OfAsync(plain.Access.WorkspaceId, Token));
        Assert.Equal(BrandProblem.InvalidLogo, await Service.ChangeLogoAsync(tenant.Access, "<svg/>"u8.ToArray(), Token));
        Assert.Equal(BrandProblem.InvalidAccent, await Service.ChangeAccentAsync(tenant.Access, "red;}", Token));
    }

    [Fact]
    public async Task Domain_CountsOnlyAfterItsRecordWasSeen()
    {
        var tenant = await database.CreateTenantAsync("Acme");
        var host = $"stats-{Guid.NewGuid():N}.example";
        Assert.Equal(BrandProblem.InvalidDomain, await Service.ChangeDomainAsync(tenant.Access, "localhost", Token));
        Assert.Equal(BrandProblem.None, await Service.ChangeDomainAsync(tenant.Access, $"https://{host}/", Token));
        var token = (await Service.ReadAsync(tenant.Access, Token))!.DomainToken!;

        Assert.Equal(BrandProblem.RecordMissing, await Service.VerifyDomainAsync(tenant.Access, Token));
        _records.Records[$"_verify.{host}"] = ["v=spf1", "verification=wrong"];
        Assert.Equal(BrandProblem.RecordMissing, await Service.VerifyDomainAsync(tenant.Access, Token));
        _records.IsDown = true;
        Assert.Equal(BrandProblem.LookupFailed, await Service.VerifyDomainAsync(tenant.Access, Token));
        await Service.UseDomainAsync(tenant.Access, isUsed: true, Token);
        Assert.Null((await Brands.OfAsync(tenant.Access.WorkspaceId, Token))!.Domain);
        Assert.Null(await Brands.ForHostAsync(host, Token));

        (_records.IsDown, _records.Records[$"_verify.{host}"]) = (false, ["v=spf1", $"verification={token}"]);
        Assert.Equal(BrandProblem.None, await Service.VerifyDomainAsync(tenant.Access, Token));
        Assert.Equal("Acme", (await Brands.ForHostAsync(host.ToUpperInvariant(), Token))!.Name);
        Assert.Null((await Brands.OfAsync(tenant.Access.WorkspaceId, Token))!.Domain);
        await Service.UseDomainAsync(tenant.Access, isUsed: true, Token);
        Assert.Equal(host, (await Brands.OfAsync(tenant.Access.WorkspaceId, Token))!.Domain);

        await Service.ChangeDomainAsync(tenant.Access, $"other-{host}", Token);
        Assert.Null(await Brands.ForHostAsync(host, Token));
        Assert.Null((await Service.ReadAsync(tenant.Access, Token))!.DomainVerifiedAt);
    }

    [Fact]
    public async Task Domain_BelongsToOneWorkspace()
    {
        var (first, second) = (await database.CreateTenantAsync(), await database.CreateTenantAsync());
        var host = $"stats-{Guid.NewGuid():N}.example";
        await Service.ChangeDomainAsync(second.Access, host, Token);
        await Service.ChangeDomainAsync(first.Access, host, Token);
        _records.Records[$"_verify.{host}"] =
        [
            $"verification={(await Service.ReadAsync(first.Access, Token))!.DomainToken}", $"verification={(await Service.ReadAsync(second.Access, Token))!.DomainToken}",
        ];

        Assert.Equal(BrandProblem.None, await Service.VerifyDomainAsync(first.Access, Token));
        Assert.Equal(BrandProblem.DomainTaken, await Service.VerifyDomainAsync(second.Access, Token));
    }

    [Fact]
    public async Task Brand_NeedsTheRoleAndThePlan()
    {
        var tenant = await database.CreateTenantAsync();
        var member = await database.JoinAsync(tenant, WorkspaceRole.Member);
        Assert.Null(await Service.ReadAsync(member, Token));
        Assert.Equal(BrandProblem.NotAllowed, await Service.ChangeAccentAsync(member, "#112233", Token));
        Assert.Equal(BrandProblem.NotAllowed, await Service.VerifyDomainAsync(member, Token));

        await Service.ChangeLogoAsync(tenant.Access, _logo, Token);
        var version = (await Brands.OfAsync(tenant.Access.WorkspaceId, Token))!.Version;
        await database.GiveAsync(tenant, new() { Sites = 1 });

        Assert.Null(await Brands.OfAsync(tenant.Access.WorkspaceId, Token));
        Assert.Null(await Brands.LogoAsync(version, Token));
        Assert.Equal(BrandProblem.NotInPlan, await Service.ChangeAccentAsync(tenant.Access, "#112233", Token));
        Assert.False((await Service.ReadAsync(tenant.Access, Token))!.IsInPlan);
        await database.GiveAsync(tenant, new() { Features = [PlanFeature.WhiteLabel] });
        Assert.True((await Brands.OfAsync(tenant.Access.WorkspaceId, Token))!.HasLogo);
    }

    [Theory]
    [InlineData("workspace_billing", "insert into workspace_billing (workspace_id, plan, plan_since, state, changed_at) values ('{0}', 'unlimited', now(), 1, now())")]
    [InlineData("workspace_brands", "insert into workspace_brands (workspace_id, version, domain_token, uses_domain, changed_at) values ('{0}', gen_random_uuid(), 'x', false, now())")]
    [InlineData("usage_notices", "insert into usage_notices (workspace_id, month, level, sent_at) values ('{0}', '2026-01-01', 1, now())")]
    [InlineData("event_usage", "insert into event_usage (workspace_id, day, slot, events) values ('{0}', '2026-01-01', 0, 1)")]
    public async Task Tables_AreClosedToOtherWorkspaces(string table, string insert)
    {
        var (mine, theirs) = (await database.CreateTenantAsync(), await database.CreateTenantAsync());
        var sql = string.Format(System.Globalization.CultureInfo.InvariantCulture, insert, theirs.Access.WorkspaceId);
        await using (var session = await database.Sessions.OpenAsync(mine.Access, Token))
        {
            await using var write = session.Command(sql);
            Assert.Equal("42501", (await Assert.ThrowsAsync<PostgresException>(() => write.ExecuteNonQueryAsync(Token))).SqlState);
        }

        await database.ExecuteAsync(sql);
        await using var reading = await database.Sessions.OpenAsync(mine.Access, Token);
        await using var read = reading.Command($"select count(*) from {table} where workspace_id = '{theirs.Access.WorkspaceId}'");
        Assert.Equal(0L, await read.ExecuteScalarAsync(Token));
    }
}
