using Npgsql;
using Visibeam.Domain.Sites;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Sites;
using Visibeam.Testing;

namespace Visibeam.Storage.Tests.Sites;

public sealed class TrackedAddressServiceTests(TestDatabase database)
{
    private const string CheckViolation = "23514";

    private readonly TrackedAddressService _addresses = new(database.Sessions, TimeProvider.System);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Link_GetsASlugAndLeavesTheListOfSitesAlone()
    {
        var tenant = await database.CreateTenantAsync();

        var link = (await _addresses.CreateAsync(tenant.Access, new(SiteKind.Link, " Spring ", null, "shop.example/sale"), Token)).Site!;
        var pixel = (await _addresses.CreateAsync(tenant.Access, new(SiteKind.Pixel, "Letter", $"Letter-{link.Id:N}"), Token)).Site!;

        Assert.Equal(("Spring", "https://shop.example/sale", "shop.example"), (link.Name, link.Destination, link.Domain));
        Assert.Equal(12, link.Slug!.Length);
        Assert.Equal(($"letter-{link.Id:N}", null, ""), (pixel.Slug, pixel.Destination, pixel.Domain));
        Assert.Equal(link.Id, Assert.Single(await _addresses.ListAsync(tenant.Access, SiteKind.Link, Token)).Id);
        Assert.Equal(pixel.Id, Assert.Single(await _addresses.ListAsync(tenant.Access, SiteKind.Pixel, Token)).Id);
        Assert.Equal(tenant.SiteId, Assert.Single(await database.Sites.ListAsync(tenant.Access, Token)).Id);
        Assert.NotNull(await database.Sites.FindAsync(tenant.Access, link.Id, Token));
    }

    [Fact]
    public async Task Slug_IsUniqueAcrossWorkspacesButNotAcrossKinds()
    {
        var mine = await database.CreateTenantAsync();
        var theirs = await database.CreateTenantAsync();
        var slug = $"taken-{mine.SiteId:N}";
        Assert.Equal(TrackedAddressProblem.None, (await _addresses.CreateAsync(theirs.Access, Link(slug), Token)).Problem);
        var other = (await _addresses.CreateAsync(mine.Access, Link(null), Token)).Site!;

        Assert.Equal(TrackedAddressProblem.SlugTaken, (await _addresses.CreateAsync(mine.Access, Link(slug.ToUpperInvariant()), Token)).Problem);
        Assert.Equal(TrackedAddressProblem.SlugTaken, (await _addresses.ChangeAsync(mine.Access, other.Id, Link(slug), Token)).Problem);
        Assert.Equal(TrackedAddressProblem.None, (await _addresses.CreateAsync(mine.Access, new(SiteKind.Pixel, "Letter", slug), Token)).Problem);
        Assert.Equal(other.Slug, Assert.Single(await _addresses.ListAsync(mine.Access, SiteKind.Link, Token)).Slug);
    }

    [Fact]
    public async Task EarlierSlugs_StayWithTheirWorkspace()
    {
        var (mine, theirs) = (await database.CreateTenantAsync(), await database.CreateTenantAsync());
        var slug = $"printed-{mine.SiteId:N}";
        var link = (await _addresses.CreateAsync(mine.Access, Link(slug), Token)).Site!;

        Assert.Equal(TrackedAddressProblem.None, (await _addresses.ChangeAsync(mine.Access, link.Id, Link($"{slug}-2"), Token)).Problem);
        Assert.Equal(TrackedAddressProblem.SlugTaken, (await _addresses.CreateAsync(theirs.Access, Link(slug), Token)).Problem);
        Assert.Equal(TrackedAddressProblem.None, (await _addresses.CreateAsync(mine.Access, Link(slug), Token)).Problem);

        await database.ExecuteAsync($"delete from sites where kind = 1 and workspace_id = '{mine.Access.WorkspaceId}'");
        Assert.Equal(TrackedAddressProblem.SlugTaken, (await _addresses.CreateAsync(theirs.Access, Link(slug), Token)).Problem);
        Assert.Equal(TrackedAddressProblem.SlugTaken, (await _addresses.CreateAsync(theirs.Access, Link($"{slug}-2"), Token)).Problem);
        Assert.Equal(TrackedAddressProblem.None, (await _addresses.CreateAsync(mine.Access, Link(slug), Token)).Problem);

        await database.ExecuteAsync($"delete from sites where workspace_id = '{mine.Access.WorkspaceId}'; delete from workspaces where id = '{mine.Access.WorkspaceId}'");
        Assert.Equal(TrackedAddressProblem.SlugTaken, (await _addresses.CreateAsync(theirs.Access, Link(slug), Token)).Problem);
    }

    [Fact]
    public async Task ReservedSlugs_AreClosedToTheHosts()
    {
        var tenant = await database.CreateTenantAsync();
        await using var session = await database.Sessions.OpenAsync(tenant.Access, Token);
        await using var command = session.Command("select count(*) from reserved_slugs");

        var refusal = await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteScalarAsync(Token));

        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, refusal.SqlState);
    }

    [Fact]
    public async Task Change_ReplacesNameSlugAndDestination()
    {
        var tenant = await database.CreateTenantAsync();
        var link = (await _addresses.CreateAsync(tenant.Access, Link(null), Token)).Site!;
        var slug = $"new-{link.Id:N}";

        Assert.Equal(TrackedAddressProblem.None, (await _addresses.ChangeAsync(tenant.Access, link.Id, new(SiteKind.Link, "Autumn", slug, "https://other.example/"), Token)).Problem);

        var changed = (await database.Sites.FindAsync(tenant.Access, link.Id, Token))!;
        Assert.Equal(("Autumn", slug, "https://other.example/", "other.example"), (changed.Name, changed.Slug, changed.Destination, changed.Domain));
    }

    [Theory]
    [InlineData("", "valid-slug", "https://shop.example/", TrackedAddressProblem.NameRequired)]
    [InlineData("Link", "valid-slug", "javascript:alert(1)", TrackedAddressProblem.InvalidDestination)]
    [InlineData("Link", "valid-slug", null, TrackedAddressProblem.InvalidDestination)]
    [InlineData("Link", "a/b/c", "https://shop.example/", TrackedAddressProblem.InvalidSlug)]
    public async Task Mistakes_AreNamed(string name, string slug, string? destination, TrackedAddressProblem expected)
    {
        var tenant = await database.CreateTenantAsync();

        Assert.Equal(expected, (await _addresses.CreateAsync(tenant.Access, new(SiteKind.Link, name, slug, destination), Token)).Problem);
        Assert.Empty(await _addresses.ListAsync(tenant.Access, SiteKind.Link, Token));
    }

    [Fact]
    public async Task Links_OfAnotherWorkspaceCannotBeSeenOrChanged()
    {
        var mine = await database.CreateTenantAsync();
        var theirs = await database.CreateTenantAsync();
        var link = (await _addresses.CreateAsync(theirs.Access, Link(null), Token)).Site!;

        Assert.Empty(await _addresses.ListAsync(mine.Access, SiteKind.Link, Token));
        Assert.Null(await database.Sites.FindAsync(mine.Access, link.Id, Token));
        Assert.Equal(TrackedAddressProblem.NotFound, (await _addresses.ChangeAsync(mine.Access, link.Id, Link("stolen-slug"), Token)).Problem);
        Assert.Equal(SiteProblem.NotFound, await database.Sites.DeleteAsync(mine.Access, link.Id, link.Name, Token));
        Assert.Equal(link.Slug, (await database.Sites.FindAsync(theirs.Access, link.Id, Token))!.Slug);
    }

    [Fact]
    public async Task Viewer_CannotCreateOrChange()
    {
        var tenant = await database.CreateTenantAsync();
        var link = (await _addresses.CreateAsync(tenant.Access, Link(null), Token)).Site!;
        await database.ExecuteAsync($"update memberships set role = {(int)WorkspaceRole.Viewer} where person_id = '{tenant.PersonId}'");
        var viewer = (await database.Workspaces.FindAsync(tenant.PersonId, tenant.Access.Slug, Token))!;

        Assert.Equal(TrackedAddressProblem.NotAllowed, (await _addresses.CreateAsync(viewer, Link(null), Token)).Problem);
        Assert.Equal(TrackedAddressProblem.NotAllowed, (await _addresses.ChangeAsync(viewer, link.Id, Link(link.Slug), Token)).Problem);
        Assert.Equal(SiteProblem.NotAllowed, await database.Sites.DeleteAsync(viewer, link.Id, link.Name, Token));
        Assert.Single(await _addresses.ListAsync(viewer, SiteKind.Link, Token));
    }

    [Fact]
    public async Task Websites_AndLinksCannotBeTurnedIntoEachOther()
    {
        var tenant = await database.CreateTenantAsync();
        var link = (await _addresses.CreateAsync(tenant.Access, Link(null), Token)).Site!;

        Assert.Equal(SiteProblem.NotFound, await database.Sites.ChangeAsync(tenant.Access, link.Id, "Shop", "evil.example", Token));
        Assert.Equal(TrackedAddressProblem.NotFound, (await _addresses.ChangeAsync(tenant.Access, tenant.SiteId, Link("some-slug"), Token)).Problem);
        Assert.Equal(TrackedAddressProblem.NotFound, (await _addresses.CreateAsync(tenant.Access, new(SiteKind.Website, "Shop", "some-slug"), Token)).Problem);
        var refusal = await Assert.ThrowsAsync<PostgresException>(() => database.ExecuteAsync($"update sites set kind = 0 where id = '{link.Id}'"));
        Assert.Equal(CheckViolation, refusal.SqlState);
    }

    private static TrackedAddressDraft Link(string? slug) => new(SiteKind.Link, "Spring", slug, "https://shop.example/sale");
}
