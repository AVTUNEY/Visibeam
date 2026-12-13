using System.Net;
using Visibeam.Domain.Plans;
using Visibeam.Storage.Branding;
using Visibeam.Testing;

namespace Visibeam.Web.Tests.Shares;

[Trait("Category", "Docker")]
public sealed class ShareBrandTests(TestDatabase database) : IDomainRecords
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public Task<IReadOnlyList<string>?> TextAsync(string name, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<string>?>([]);

    [Fact]
    public async Task SharedPages_ShowTheBrandOfTheirOwner()
    {
        await using var host = new WebHost(database);
        var (branded, plain) = (await ShareSite.CreateAsync(database), await ShareSite.CreateAsync(database));
        await database.GiveAsync(branded.Tenant, new() { Features = [PlanFeature.WhiteLabel] });
        var service = new BrandingService(database.Sessions, this, TimeProvider.System);
        await service.ChangeLogoAsync(branded.Tenant.Access, Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAABgAAAAQCAIAAACDRijCAAAAGUlEQVR4nGNgKHxMHTRq0KhBowaNGkQZAgBkJv4Q0qEFZQAAAABJRU5ErkJggg=="), Token);
        await service.ChangeAccentAsync(branded.Tenant.Access, "#e8590c", Token);
        var brand = (await new WorkspaceBrands(database.Web, database.Sessions).OfAsync(branded.Tenant.Access.WorkspaceId, Token))!;

        var page = await host.CreateVisitor().GetStringAsync(await branded.ShareAsync(), Token);

        Assert.Contains(Paths.BrandLogo(brand.Version), page, StringComparison.Ordinal);
        Assert.Contains(Paths.BrandStyle(brand.Version), page, StringComparison.Ordinal);
        Assert.DoesNotContain("/brands/", await host.CreateVisitor().GetStringAsync(await plain.ShareAsync(), Token), StringComparison.Ordinal);
    }

    [Fact]
    public async Task SharedPages_CloseWithTheWorkspace()
    {
        await using var host = new WebHost(database);
        var site = await ShareSite.CreateAsync(database);
        var share = await site.ShareAsync();
        await database.GiveAsync(site.Tenant, new() { WhenPastDue = PastDueRule.NoAccess, PastDueDays = 0 });
        using var open = await host.CreateVisitor().GetAsync(share, Token);
        Assert.Equal(HttpStatusCode.OK, open.StatusCode);

        await database.MissPaymentAsync(site.Tenant, EventBuilder.Start);

        using var closed = await host.CreateVisitor().GetAsync(share, Token);
        Assert.Equal(HttpStatusCode.NotFound, closed.StatusCode);
        Assert.DoesNotContain("shop.example", await closed.Content.ReadAsStringAsync(Token), StringComparison.Ordinal);
    }
}
