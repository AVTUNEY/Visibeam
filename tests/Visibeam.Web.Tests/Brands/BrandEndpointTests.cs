using System.Net;
using Visibeam.Domain.Branding;
using Visibeam.Domain.Plans;
using Visibeam.Storage.Branding;
using Visibeam.Testing;
using Visibeam.Web.Brands;
using Visibeam.Web.Mail;

namespace Visibeam.Web.Tests.Brands;

[Trait("Category", "Docker")]
public sealed class BrandEndpointTests(TestDatabase database) : IDomainRecords
{
    private static readonly byte[] _logo = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAABgAAAAQCAIAAACDRijCAAAAGUlEQVR4nGNgKHxMHTRq0KhBowaNGkQZAgBkJv4Q0qEFZQAAAABJRU5ErkJggg==");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private BrandingService Service => new(database.Sessions, this, TimeProvider.System);

    private WorkspaceBrands Brands => new(database.Web, database.Sessions);

    public async Task<IReadOnlyList<string>?> TextAsync(string name, CancellationToken cancellationToken) =>
        [BrandDomain.RecordValue(await database.ScalarAsync<string>($"select domain_token from workspace_brands where '_verify.' || domain = '{name}'"))];

    [Fact]
    public async Task LogoAndColour_AreServedByTheirVersionWithTightHeaders()
    {
        await using var host = new WebHost(database);
        var tenant = await BrandedAsync("Acme");
        await Service.ChangeLogoAsync(tenant.Access, _logo, Token);
        await Service.ChangeAccentAsync(tenant.Access, "#ffe600", Token);
        var brand = (await Brands.OfAsync(tenant.Access.WorkspaceId, Token))!;

        using var logo = await host.CreateVisitor().GetAsync(Paths.BrandLogo(brand.Version), Token);
        using var style = await host.CreateVisitor().GetAsync(Paths.BrandStyle(brand.Version), Token);
        using var unknown = await host.CreateVisitor().GetAsync(Paths.BrandLogo(Guid.NewGuid()), Token);

        Assert.Equal((HttpStatusCode.OK, "image/png"), (logo.StatusCode, logo.Content.Headers.ContentType!.MediaType));
        Assert.Equal("default-src 'none'; sandbox", logo.Headers.GetValues("Content-Security-Policy").Single());
        Assert.Equal("nosniff", logo.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal(_logo, await logo.Content.ReadAsByteArrayAsync(Token));
        Assert.Contains($"--beam: {brand.Accent!.Light};", await style.Content.ReadAsStringAsync(Token), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);

        var page = await (await TestPosts.SignInAsync(host, database, tenant)).ReadAsync(Paths.Workspace(tenant.Access.Slug));
        Assert.Contains(Paths.BrandLogo(brand.Version), page, StringComparison.Ordinal);
        Assert.Contains(Paths.BrandStyle(brand.Version), page, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SignIn_ShowsTheBrandOfAProvenDomainOnly()
    {
        await using var host = new WebHost(database);
        var tenant = await BrandedAsync($"Acme-{Guid.NewGuid():N}");
        var address = $"stats-{Guid.NewGuid():N}.example";
        await Service.ChangeDomainAsync(tenant.Access, address, Token);
        Assert.DoesNotContain(tenant.Access.Name, await SignInPageAsync(host, address), StringComparison.Ordinal);

        Assert.Equal(BrandProblem.None, await Service.VerifyDomainAsync(tenant.Access, Token));

        Assert.Contains(tenant.Access.Name, await SignInPageAsync(host, address), StringComparison.Ordinal);
        Assert.DoesNotContain(tenant.Access.Name, await SignInPageAsync(host, "localhost"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Mail_CarriesTheBrandAndItsAddress()
    {
        var (tenant, plain) = (await BrandedAsync("Acme"), await database.CreateTenantAsync());
        var address = $"stats-{Guid.NewGuid():N}.example";
        var mail = new BrandedMail(Brands, new() { PublicUrl = "https://visibeam.example/" });
        var document = new MailDocument("en", "Title", "", new("Open", "https://visibeam.example/w/acme"), "", new("Stop", "https://visibeam.example/unsubscribe/1"));
        await Service.ChangeLogoAsync(tenant.Access, _logo, Token);
        await Service.ChangeDomainAsync(tenant.Access, address, Token);
        Assert.Equal("https://visibeam.example/w/acme", (await mail.ApplyAsync(tenant.Access, document, Token)).Action.Url);

        await Service.VerifyDomainAsync(tenant.Access, Token);
        await Service.UseDomainAsync(tenant.Access, isUsed: true, Token);
        var branded = await mail.ApplyAsync(tenant.Access, document, Token);

        Assert.Equal(($"https://{address}/w/acme", $"https://{address}/unsubscribe/1"), (branded.Action.Url, branded.Unsubscribe.Url));
        Assert.StartsWith($"https://{address}/brands/", branded.Brand!.LogoUrl, StringComparison.Ordinal);
        Assert.Same(document, await mail.ApplyAsync(plain.Access, document, Token));
    }

    private async Task<TestTenant> BrandedAsync(string name)
    {
        var tenant = await database.CreateTenantAsync(name);
        await database.GiveAsync(tenant, new() { Features = [PlanFeature.WhiteLabel] });
        return tenant;
    }

    private static async Task<string> SignInPageAsync(WebHost host, string address)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, Paths.SignIn) { Headers = { Host = address } };
        using var response = await host.CreateVisitor().SendAsync(request, Token);
        return await response.Content.ReadAsStringAsync(Token);
    }
}
