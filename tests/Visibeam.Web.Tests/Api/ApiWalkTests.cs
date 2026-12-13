using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Visibeam.Domain.Plans;
using Visibeam.Storage.Keys;
using Visibeam.Testing;
using Visibeam.Web.Api.Document;

namespace Visibeam.Web.Tests.Api;

[Trait("Category", "Docker")]
public sealed class ApiWalkTests(TestDatabase database)
{
    private const int FewestOperations = 120;
    private static readonly string[] _withoutIds = ["getMe", "listWorkspaces"];

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Document_HoldsEveryMappedEndpoint()
    {
        await using var host = Host();
        var mapped = host.Services.GetServices<EndpointDataSource>().SelectMany(static source => source.Endpoints).OfType<RouteEndpoint>()
            .Where(static endpoint => endpoint.RoutePattern.RawText!.StartsWith("/api/", StringComparison.Ordinal) && endpoint.Metadata.GetMetadata<IAuthorizeData>() is not null)
            .Select(static endpoint => endpoint.Metadata.GetRequiredMetadata<EndpointNameMetadata>().EndpointName).Order(StringComparer.Ordinal);
        var caller = await CallerAsync(host, null);

        Assert.Equal(mapped, caller.Operations.Select(static item => (string)item.Operation["operationId"]!).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task EveryOperation_WorksWithItsOwnKey()
    {
        await using var host = Host();
        var mine = await ApiTenant.CreateAsync(database, host);
        var owner = await CallerAsync(host, await mine.KeyAsync(mayChange: true));
        await mine.SaveAsync(owner);
        var ordered = owner.Operations.OrderBy(static item => item.Path.EndsWith("/reset", StringComparison.Ordinal) ? 50 : item.Method == "delete" ? 100 - item.Path.Count(static character => character == '/') : 0)
            .Select(static item => (string)item.Operation["operationId"]!).ToArray();
        Assert.True(ordered.Length >= FewestOperations);

        var failed = new List<string>();
        foreach (var name in ordered)
        {
            var answer = await RunOwnAsync(owner, mine, name);
            if ((int)answer.Status is < 200 or >= 300)
            {
                failed.Add($"{name}: {answer.Status} {answer.Body}");
            }
        }

        Assert.Empty(failed);
    }

    [Fact]
    public async Task KeyOfAnotherWorkspace_ReachesNothingThroughAnyOperation()
    {
        await using var host = Host();
        var theirs = await ApiTenant.CreateAsync(database, host);
        await theirs.SaveAsync(await CallerAsync(host, await theirs.KeyAsync(mayChange: true)));
        var mine = await database.CreateTenantAsync("Stranger");
        var stranger = await CallerAsync(host, await new ApiTenant(database, host, mine).KeyAsync(mayChange: true));
        var before = await theirs.StateAsync();

        await AllAsync(stranger, theirs.Ids, (name, answer) =>
        {
            Assert.True(answer.Status == (_withoutIds.Contains(name) ? HttpStatusCode.OK : HttpStatusCode.NotFound), $"{name}: {answer.Status} {answer.Body}");
            Assert.DoesNotContain(ApiTenant.Marker, answer.Body, StringComparison.Ordinal);
            Assert.DoesNotContain(theirs.Tenant.Access.WorkspaceId.ToString(), answer.Body, StringComparison.Ordinal);
        });

        Assert.Equal(before, await theirs.StateAsync());
    }

    [Fact]
    public async Task IdsOfAnotherWorkspace_AreNotFoundBelowMyOwnSite()
    {
        await using var host = Host();
        var theirs = await ApiTenant.CreateAsync(database, host);
        await theirs.SaveAsync(await CallerAsync(host, await theirs.KeyAsync(mayChange: true)));
        var mine = await database.CreateTenantAsync("Stranger");
        var stranger = await CallerAsync(host, await new ApiTenant(database, host, mine).KeyAsync(mayChange: true));
        var mixed = new Dictionary<string, Guid>(theirs.Ids) { ["workspaceId"] = mine.Access.WorkspaceId, ["siteId"] = mine.SiteId };
        var before = await theirs.StateAsync();
        var deep = stranger.Operations.Where(static item => item.Path.Split('/').Count(static part => part.StartsWith('{')) > 1 && !item.Path.Contains("{kind}", StringComparison.Ordinal))
            .Select(static item => (string)item.Operation["operationId"]!).ToArray();

        Assert.True(deep.Length > 30);
        foreach (var name in deep)
        {
            var answer = await stranger.SendAsync(name, mixed);
            if (name == "listBoardShares")
            {
                Assert.Equal("""{"items":[]}""", answer.Body);
                continue;
            }

            Assert.True(answer.Status == HttpStatusCode.NotFound, $"{name}: {answer.Status} {answer.Body}");
            Assert.DoesNotContain(ApiTenant.Marker, answer.Body, StringComparison.Ordinal);
        }

        Assert.Equal(before, await theirs.StateAsync());
    }

    [Fact]
    public async Task ReadOnlyKey_ChangesNothingThroughAnyOperation()
    {
        await using var host = Host();
        var mine = await ApiTenant.CreateAsync(database, host);
        await mine.SaveAsync(await CallerAsync(host, await mine.KeyAsync(mayChange: true)));
        var reader = await CallerAsync(host, await mine.KeyAsync(mayChange: false));
        var before = await mine.StateAsync();
        var changing = reader.Operations.Where(static item => item.Method != "get").Select(static item => (string)item.Operation["operationId"]!).ToArray();

        Assert.True(changing.Length >= 45);
        foreach (var name in changing)
        {
            var answer = await reader.SendAsync(name, mine.Ids);
            Assert.True(answer is { Status: HttpStatusCode.Forbidden, IsProblem: true }, $"{name}: {answer.Status} {answer.Body}");
            Assert.Contains("readOnlyKey", answer.Body, StringComparison.Ordinal);
        }

        Assert.Equal(before, await mine.StateAsync());
    }

    [Fact]
    public async Task KeyOfARemovedMember_ReachesNothingThroughAnyOperation()
    {
        await using var host = Host();
        var mine = await ApiTenant.CreateAsync(database, host);
        var key = await mine.KeyAsync(mayChange: true);
        await mine.SaveAsync(await CallerAsync(host, key));
        var before = await mine.StateAsync();
        await database.ExecuteAsync($"delete from memberships where person_id = '{mine.Tenant.PersonId}'");

        await AllAsync(await CallerAsync(host, key), mine.Ids, (name, answer) =>
        {
            Assert.True(answer.Status == (_withoutIds.Contains(name) ? HttpStatusCode.OK : HttpStatusCode.NotFound), $"{name}: {answer.Status}");
            Assert.DoesNotContain(mine.Tenant.Access.WorkspaceId.ToString(), answer.Body, StringComparison.Ordinal);
        });
        Assert.Equal(before, await mine.StateAsync());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task EndedKey_IsRefusedByEveryOperation(bool isRevoked)
    {
        await using var host = Host();
        var mine = await ApiTenant.CreateAsync(database, host);
        var key = await mine.KeyAsync(mayChange: true);
        await mine.SaveAsync(await CallerAsync(host, key));
        var before = await mine.StateAsync();
        if (isRevoked)
        {
            var keys = host.Services.GetRequiredService<KeyService>();
            await keys.RevokeAsync(mine.Tenant.PersonId, Assert.Single(await keys.ListAsync(mine.Tenant.PersonId, Token)).Id, Token);
        }
        else
        {
            await database.ExecuteAsync($"update people set disabled_at = now() where id = '{mine.Tenant.PersonId}'");
        }

        await AllAsync(await CallerAsync(host, key), mine.Ids, static (name, answer) =>
            Assert.True(answer is { Status: HttpStatusCode.Unauthorized, IsProblem: true }, $"{name}: {answer.Status}"));
        Assert.Equal(before, await mine.StateAsync());
    }

    [Fact]
    public async Task ClosedWorkspace_IsRefusedByEveryOperation()
    {
        await using var host = Host();
        var mine = await ApiTenant.CreateAsync(database, host);
        var owner = await CallerAsync(host, await mine.KeyAsync(mayChange: true));
        await mine.SaveAsync(owner);
        await database.GiveAsync(mine.Tenant, new() { WhenPastDue = PastDueRule.NoAccess, PastDueDays = 0 });
        Assert.Equal(HttpStatusCode.OK, (await owner.SendAsync("getOverview", mine.Ids)).Status);
        var before = await mine.StateAsync();
        await database.MissPaymentAsync(mine.Tenant, EventBuilder.Start);

        await AllAsync(owner, mine.Ids, static (name, answer) =>
        {
            var isList = _withoutIds.Contains(name);
            Assert.True(answer.Status == (isList ? HttpStatusCode.OK : HttpStatusCode.Forbidden), $"{name}: {answer.Status} {answer.Body}");
            Assert.Contains(isList ? "\"isClosed\":true" : "\"code\":\"workspaceClosed\"", answer.Body, StringComparison.Ordinal);
        });

        Assert.Equal(before, await mine.StateAsync());
    }

    [Fact]
    public async Task ClosedWorkspace_IsNotRevealedToAStranger()
    {
        await using var host = Host();
        var theirs = await ApiTenant.CreateAsync(database, host);
        await database.GiveAsync(theirs.Tenant, new() { WhenPastDue = PastDueRule.NoAccess, PastDueDays = 0 });
        await database.MissPaymentAsync(theirs.Tenant, EventBuilder.Start);
        var stranger = await CallerAsync(host, await new ApiTenant(database, host, await database.CreateTenantAsync()).KeyAsync(mayChange: true));

        Assert.Equal(HttpStatusCode.NotFound, (await stranger.SendAsync("getOverview", theirs.Ids)).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.SendAsync("listSites", theirs.Ids)).Status);
    }

    private static string[] Names(ApiCaller caller) => [.. caller.Operations.Select(static item => (string)item.Operation["operationId"]!)];

    private static async Task AllAsync(ApiCaller caller, IReadOnlyDictionary<string, Guid> ids, Action<string, ApiAnswer> check)
    {
        var names = Names(caller);
        Assert.True(names.Length >= FewestOperations);
        foreach (var name in names)
        {
            check(name, await caller.SendAsync(name, ids));
        }
    }

    private static async Task<ApiAnswer> RunOwnAsync(ApiCaller owner, ApiTenant mine, string name)
    {
        var ids = new Dictionary<string, Guid>(mine.Ids);
        Action<JsonNode>? change = null;
        switch (name)
        {
            case "changeLink" or "changePixel":
                var made = await owner.SendAsync(name == "changeLink" ? "createLink" : "createPixel", ids);
                ids["siteId"] = JsonDocument.Parse(made.Body).RootElement.GetProperty("id").GetGuid();
                break;
            case "changeBoard":
                var board = JsonDocument.Parse((await owner.SendAsync("getBoard", ids)).Body).RootElement.GetProperty("updatedAt").GetString();
                change = body => body["basedOn"] = board;
                break;
            case "getDashboard":
                await owner.SendAsync("changeDashboard", ids);
                break;
            case "changeDashboard":
                var dashboard = await owner.SendAsync("getDashboard", ids);
                var basedOn = dashboard.Status == HttpStatusCode.OK ? JsonDocument.Parse(dashboard.Body).RootElement.GetProperty("updatedAt").GetString() : null;
                change = body => body["basedOn"] = basedOn;
                break;
            case "changeBoardShare" or "switchBoardShare" or "deleteBoardShare":
                ids["shareId"] = JsonDocument.Parse((await owner.SendAsync("createBoardShare", ids)).Body).RootElement.GetProperty("id").GetGuid();
                break;
        }

        return await owner.SendAsync(name, ids, change);
    }

    private static async Task<ApiCaller> CallerAsync(WebHost host, string? key) =>
        new(host, JsonNode.Parse(await host.CreateVisitor().GetStringAsync(ApiDocument.Address, Token))!, key);

    private WebHost Host() => new(database, new()
    {
        ["Api:RequestsPerMinute"] = "100000",
        ["Mail:Folder"] = Path.Combine(Path.GetTempPath(), $"visibeam-mail-{Guid.NewGuid():N}"),
        ["Mail:PublicUrl"] = "http://localhost",
    });
}
