using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Visibeam.Storage.Keys;
using Visibeam.Testing;
using Visibeam.Web.Api;

namespace Visibeam.Web.Tests.Api;

[Trait("Category", "Docker")]
public sealed partial class KeyApiTests(TestDatabase database)
{
    private const string Me = "/api/v1/me";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Me_NamesThePersonAndTheWorkspacesOfTheKey()
    {
        await using var host = new WebHost(database);
        var tenant = await database.CreateTenantAsync("Mine");
        var key = await KeyAsync(host, tenant, true);

        using var answer = await AskAsync(host, Me, $"Bearer {key}");

        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        Assert.True(answer.Headers.CacheControl!.NoStore);
        var me = JsonDocument.Parse(await answer.Content.ReadAsStringAsync(Token)).RootElement;
        Assert.Equal("Test", me.GetProperty("person").GetString());
        Assert.True(me.GetProperty("mayChange").GetBoolean());
        Assert.Equal(tenant.Access.WorkspaceId, Assert.Single(me.GetProperty("workspaces").EnumerateArray()).GetProperty("id").GetGuid());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Bearer")]
    [InlineData("Bearer ")]
    [InlineData("Bearer key_made-up")]
    [InlineData("Basic a2V5Og==")]
    public async Task Me_NeedsAValidKey(string? authorization)
    {
        await using var host = new WebHost(database);

        using var answer = await AskAsync(host, Me, authorization);

        Assert.Equal(HttpStatusCode.Unauthorized, answer.StatusCode);
        Assert.Equal("Bearer", answer.Headers.WwwAuthenticate.ToString());
    }

    [Fact]
    public async Task SignInCookie_IsNotAKeyAndAKeyIsNotInTheAddress()
    {
        await using var host = new WebHost(database);
        var tenant = await database.CreateTenantAsync();
        var key = await KeyAsync(host, tenant, false);
        var session = await TestPeople.SignInAsync(database, tenant);

        Assert.Equal(HttpStatusCode.Unauthorized, (await host.CreateVisitor(session).GetAsync(Me, Token)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await AskAsync(host, $"{Me}?key={key}&access_token={key}", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await AskAsync(host, Me, $"Bearer {session}")).StatusCode);
        Assert.Equal(Paths.SignIn, (await host.CreateVisitor(key).GetAsync(Paths.Account, Token)).Headers.Location!.OriginalString.Split('?')[0]);
    }

    [Fact]
    public async Task RevokedKey_StopsAtOnce()
    {
        await using var host = new WebHost(database);
        var tenant = await database.CreateTenantAsync();
        var key = await KeyAsync(host, tenant, false);
        var keys = host.Services.GetRequiredService<KeyService>();
        Assert.Equal(HttpStatusCode.OK, (await AskAsync(host, Me, $"Bearer {key}")).StatusCode);

        await keys.RevokeAsync(tenant.PersonId, Assert.Single(await keys.ListAsync(tenant.PersonId, Token)).Id, Token);

        Assert.Equal(HttpStatusCode.Unauthorized, (await AskAsync(host, Me, $"Bearer {key}")).StatusCode);
    }

    [Fact]
    public async Task Key_OpensNoEndpointOutsideTheApi()
    {
        await using var host = new WebHost(database);
        await database.ExecuteAsync("update installation set completed_at = coalesce(completed_at, now())");
        var tenant = await database.CreateTenantAsync();
        await database.ExecuteAsync($"update people set role = 3 where id = '{tenant.PersonId}'");
        var key = await KeyAsync(host, tenant, true);
        var endpoints = host.Services.GetServices<EndpointDataSource>().SelectMany(static source => source.Endpoints).OfType<RouteEndpoint>().ToArray();
        var open = endpoints.Where(static endpoint => endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Any(static data => data.Policy == KeyAuthentication.Policy)).ToArray();

        Assert.NotEmpty(open);
        Assert.All(open, static endpoint => Assert.True(
            endpoint.RoutePattern.RawText!.StartsWith($"{KeyApi.Root}/", StringComparison.Ordinal) || endpoint.RoutePattern.RawText.Trim('/') == "mcp", endpoint.RoutePattern.RawText));
        var guarded = endpoints.Where(static endpoint => endpoint.Metadata.GetMetadata<IAuthorizeData>() is { Policy: null })
            .Select(endpoint => Fill(endpoint.RoutePattern.RawText!, tenant)).Distinct().ToArray();
        Assert.Contains(Paths.Account, guarded);
        Assert.Contains(Paths.Administration, guarded);
        foreach (var path in guarded)
        {
            using var answer = await AskAsync(host, path, $"Bearer {key}");
            Assert.True(
                answer.StatusCode == HttpStatusCode.Found && answer.Headers.Location!.OriginalString.StartsWith(Paths.SignIn, StringComparison.Ordinal),
                $"{path} answered {answer.StatusCode} to a key.");
        }
    }

    [Theory]
    [InlineData(Paths.Account, "password")]
    [InlineData(Paths.Account, "new-key")]
    [InlineData(Paths.SecondFactor, "turn-off")]
    [InlineData(Paths.Administration, "add-person")]
    [InlineData(Paths.InstallationSettings, "installation")]
    [InlineData(Paths.Join, "create")]
    public async Task Key_PostsNoForm(string path, string handler)
    {
        await using var host = new WebHost(database);
        var tenant = await database.CreateTenantAsync();
        var key = await KeyAsync(host, tenant, true);
        var visitor = host.CreateVisitor();
        var (cookie, token) = await TestForms.OpenAsync(visitor, Paths.SignIn);
        using var request = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["_handler"] = handler, [TestForms.TokenField] = token, ["Draft.Name"] = "x", ["Form.Name"] = "Stolen" }),
        };
        request.Headers.Add("Cookie", cookie);
        request.Headers.Add("Authorization", $"Bearer {key}");

        using var answer = await visitor.SendAsync(request, Token);

        Assert.StartsWith(Paths.SignIn, answer.Headers.Location!.OriginalString, StringComparison.Ordinal);
        Assert.Equal(1L, await database.ScalarAsync<long>($"select count(*) from api_keys where person_id = '{tenant.PersonId}'"));
        Assert.Equal(1L, await database.ScalarAsync<long>($"select count(*) from memberships where person_id = '{tenant.PersonId}'"));
    }

    [Fact]
    public async Task SettingsPage_CreatesShowsOnceAndRevokes()
    {
        await using var host = new WebHost(database);
        var tenant = await database.CreateTenantAsync("Mine");
        var theirs = await database.CreateTenantAsync("Theirs");
        var me = await TestPosts.SignInAsync(host, database, tenant);
        var fields = new Dictionary<string, string> { ["Draft.Name"] = "Nightly", ["Draft.Rights"] = "change", ["Draft.Workspaces"] = $"{theirs.Access.WorkspaceId}" };

        Assert.Contains("Choose at least one workspace", (await me.PostAsync(Paths.Account, "new-key", fields)).Page, StringComparison.Ordinal);
        fields["Draft.Workspaces"] = $"{tenant.Access.WorkspaceId}";
        Assert.Contains("Choose today or a later day", (await me.PostAsync(Paths.Account, "new-key", new Dictionary<string, string>(fields) { ["Draft.LastDay"] = "2020-01-01" })).Page, StringComparison.Ordinal);
        fields["Draft.LastDay"] = "2999-12-31";
        var page = (await me.PostAsync(Paths.Account, "new-key", fields)).Page;
        var key = page.Split("id=\"new-key\"")[1].Split('>')[1].Split('<')[0];

        Assert.Equal(HttpStatusCode.OK, (await AskAsync(host, Me, $"Bearer {key}")).StatusCode);
        var later = await me.ReadAsync(Paths.Account);
        Assert.DoesNotContain(key, later, StringComparison.Ordinal);
        Assert.Contains("Nightly", later, StringComparison.Ordinal);
        Assert.Contains("12/31/2999", later, StringComparison.Ordinal);
        var id = await database.ScalarAsync<Guid>($"select id from api_keys where person_id = '{tenant.PersonId}'");
        var stranger = await TestPosts.SignInAsync(host, database, theirs);
        Assert.Equal(HttpStatusCode.BadRequest, (await stranger.PostAsync(Paths.Account, $"revoke-{id}", new Dictionary<string, string>())).Status);
        Assert.Equal(HttpStatusCode.Found, (await me.PostAsync(Paths.Account, $"revoke-{id}", new Dictionary<string, string>())).Status);
        Assert.Equal(HttpStatusCode.Unauthorized, (await AskAsync(host, Me, $"Bearer {key}")).StatusCode);
    }

    private static string Fill(string pattern, TestTenant tenant) => "/" + Parameter().Replace(pattern.Trim('/'), part =>
        part.Value.Contains("slug", StringComparison.OrdinalIgnoreCase) ? tenant.Access.Slug
        : part.Value.Contains("guid", StringComparison.OrdinalIgnoreCase) ? $"{tenant.SiteId}"
        : "pages");

    [GeneratedRegex(@"\{[^}]+\}")]
    private static partial Regex Parameter();

    private static async Task<HttpResponseMessage> AskAsync(WebHost host, string path, string? authorization)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.TryAddWithoutValidation("Authorization", authorization);
        return await host.CreateVisitor().SendAsync(request, Token);
    }

    private static async Task<string> KeyAsync(WebHost host, TestTenant tenant, bool mayChange) =>
        (await host.Services.GetRequiredService<KeyService>().CreateAsync(tenant.PersonId, new("Export", mayChange, [tenant.Access.WorkspaceId], null), Token)).Key!;
}
