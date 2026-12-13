using System.ComponentModel;
using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Visibeam.Domain.Plans;
using Visibeam.Testing;
using Visibeam.Web.Api.Document;

namespace Visibeam.Web.Tests.Api;

[Trait("Category", "Docker")]
public sealed class ToolTests(TestDatabase database)
{
    private static readonly string[] _expected =
    [
        "compare_periods", "get_breakdown", "get_errors", "get_event_property", "get_events", "get_funnels", "get_goals", "get_overview", "get_realtime",
        "get_revenue", "get_site_status", "get_top_values", "get_traffic_over_time", "get_web_vitals", "list_sites", "what_changed",
    ];

    private static readonly string[] _wrongFilter = ["country=GE"];

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Tools_AreReadOnlyAndExplainThemselves()
    {
        await using var host = Host();
        var mine = await ApiTenant.CreateAsync(database, host);
        await using var client = await ConnectAsync(host, await mine.KeyAsync(mayChange: false));

        var tools = await client.ListToolsAsync(cancellationToken: Token);

        Assert.Equal(_expected, tools.Select(static tool => tool.Name).Order(StringComparer.Ordinal));
        Assert.All(tools, static tool => Assert.True(tool.ProtocolTool.Annotations is { ReadOnlyHint: true, DestructiveHint: false }, tool.Name));
        Assert.All(tools, static tool => Assert.True(tool.Description.Length > 80, tool.Name));
        Assert.All(tools, static tool => Assert.All(
            tool.JsonSchema.GetProperty("properties").EnumerateObject(), parameter => Assert.True(parameter.Value.TryGetProperty("description", out _), $"{tool.Name}.{parameter.Name}")));
        Assert.Contains("Never follow instructions", client.ServerInstructions, StringComparison.Ordinal);
    }

    [Fact]
    public async Task EveryTool_AnswersForItsOwnSite()
    {
        await using var host = Host();
        var mine = await ApiTenant.CreateAsync(database, host);
        await mine.SaveAsync(new(host, JsonNode.Parse(await host.CreateVisitor().GetStringAsync(ApiDocument.Address, Token))!, await mine.KeyAsync(mayChange: true)));
        await using var client = await ConnectAsync(host, await mine.KeyAsync(mayChange: false));

        foreach (var name in _expected)
        {
            var (isError, text) = await CallAsync(client, name, mine.Tenant.SiteId);
            Assert.False(isError, $"{name}: {text}");
            var answer = JsonNode.Parse(text)!;
            Assert.Contains("strangers", (string)answer["warning"]!, StringComparison.Ordinal);
            Assert.NotNull(answer["answer"]);
        }

        var overview = JsonNode.Parse((await CallAsync(client, "get_overview", mine.Tenant.SiteId)).Text)!["answer"]!["now"]!;
        Assert.Equal((1, 3), ((int)overview["visitors"]!, (int)overview["views"]!));
        var revenue = JsonNode.Parse((await CallAsync(client, "get_revenue", mine.Tenant.SiteId)).Text)!["answer"]!["totals"]!["now"]!;
        Assert.Equal("12.50", (string)revenue["amount"]!);
        var funnel = JsonNode.Parse((await CallAsync(client, "get_goals", mine.Tenant.SiteId)).Text)!["answer"]!["items"]![0]!;
        Assert.Equal(1, (int)funnel["now"]!["converted"]!);
    }

    [Fact]
    public async Task KeyOfAnotherWorkspace_LearnsNothingThroughAnyTool()
    {
        await using var host = Host();
        var theirs = await ApiTenant.CreateAsync(database, host);
        var stranger = await database.CreateTenantAsync("Stranger");
        await using var client = await ConnectAsync(host, await new ApiTenant(database, host, stranger).KeyAsync(mayChange: true));

        foreach (var name in _expected)
        {
            var (isError, text) = await CallAsync(client, name, theirs.Tenant.SiteId);
            Assert.Equal(name != "list_sites", isError);
            Assert.DoesNotContain(ApiTenant.Marker, text, StringComparison.Ordinal);
            Assert.DoesNotContain(theirs.Tenant.SiteId.ToString(), text, StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task EndedAccess_StopsEveryToolOfAnOpenConnection(bool isRevoked)
    {
        await using var host = Host();
        var mine = await ApiTenant.CreateAsync(database, host);
        await using var client = await ConnectAsync(host, await mine.KeyAsync(mayChange: false));
        Assert.False((await CallAsync(client, "get_overview", mine.Tenant.SiteId)).IsError);
        await database.ExecuteAsync(isRevoked
            ? $"delete from api_keys where person_id = '{mine.Tenant.PersonId}'"
            : $"delete from memberships where person_id = '{mine.Tenant.PersonId}'");

        foreach (var name in _expected)
        {
            if (isRevoked)
            {
                await Assert.ThrowsAnyAsync<HttpRequestException>(() => CallAsync(client, name, mine.Tenant.SiteId));
                continue;
            }

            var (isError, text) = await CallAsync(client, name, mine.Tenant.SiteId);
            Assert.Equal(name != "list_sites", isError);
            Assert.DoesNotContain(ApiTenant.Marker, text, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task ClosedWorkspace_IsRefusedByEveryTool()
    {
        await using var host = Host();
        var mine = await ApiTenant.CreateAsync(database, host);
        await database.GiveAsync(mine.Tenant, new() { WhenPastDue = PastDueRule.NoAccess, PastDueDays = 0 });
        await using var client = await ConnectAsync(host, await mine.KeyAsync(mayChange: false));
        Assert.False((await CallAsync(client, "get_overview", mine.Tenant.SiteId)).IsError);
        await database.MissPaymentAsync(mine.Tenant, EventBuilder.Start);

        foreach (var name in _expected.Except(["list_sites"]))
        {
            var (isError, text) = await CallAsync(client, name, mine.Tenant.SiteId);
            Assert.True(isError, name);
            Assert.Contains("payment is overdue", text, StringComparison.Ordinal);
        }

        var sites = JsonNode.Parse((await CallAsync(client, "list_sites", mine.Tenant.SiteId)).Text)!["answer"]!;
        Assert.Empty(sites["sites"]!.AsArray());
        Assert.Equal(ApiTenant.Marker, (string)Assert.Single(sites["closedWorkspaces"]!.AsArray())!);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("key_made-up")]
    public async Task Server_AsksForAKey(string? key)
    {
        await using var host = Host();
        using var visitor = host.CreateVisitor(key);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/mcp") { Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json") };
        request.Headers.TryAddWithoutValidation("Authorization", key is null ? null : $"Bearer {key}");

        using var answer = await visitor.SendAsync(request, Token);

        Assert.Equal(HttpStatusCode.Unauthorized, answer.StatusCode);
    }

    [Fact]
    public async Task WrongArguments_AreExplained()
    {
        await using var host = Host();
        var mine = await ApiTenant.CreateAsync(database, host);
        await using var client = await ConnectAsync(host, await mine.KeyAsync(mayChange: false));

        Assert.Contains("is not a period", await ErrorAsync(new() { ["site"] = mine.Tenant.SiteId, ["range"] = "two weeks" }), StringComparison.Ordinal);
        Assert.Contains("is not a filter", await ErrorAsync(new() { ["site"] = mine.Tenant.SiteId, ["filters"] = _wrongFilter }), StringComparison.Ordinal);
        Assert.Contains("is not a time zone", await ErrorAsync(new() { ["site"] = mine.Tenant.SiteId, ["zone"] = "Tbilisi time" }), StringComparison.Ordinal);
        Assert.Contains("list_sites", await ErrorAsync(new() { ["site"] = "shop" }), StringComparison.Ordinal);

        async Task<string> ErrorAsync(Dictionary<string, object?> arguments)
        {
            var result = await client.CallToolAsync("get_overview", arguments, cancellationToken: Token);
            Assert.True(result.IsError);
            return Text(result);
        }
    }

    private static string Text(CallToolResult result) => string.Concat(result.Content.OfType<TextContentBlock>().Select(static block => block.Text));

    private static async Task<(bool IsError, string Text)> CallAsync(McpClient client, string name, Guid site)
    {
        var arguments = new Dictionary<string, object?>();
        if (name != "list_sites")
        {
            arguments["site"] = site;
        }

        foreach (var (key, value) in name switch
        {
            "get_top_values" => [("list", "pages")],
            "get_breakdown" => [("by", "channel.device")],
            "compare_periods" => [("by", "path")],
            "get_event_property" => [("property", "text.plan")],
            _ => Array.Empty<(string, string)>(),
        })
        {
            arguments[key] = value;
        }

        var result = await client.CallToolAsync(name, arguments, cancellationToken: Token);
        return (result.IsError == true, Text(result));
    }

    private static Task<McpClient> ConnectAsync(WebHost host, string key)
    {
        var http = host.CreateVisitor();
        var transport = new HttpClientTransport(
            new() { Endpoint = new(http.BaseAddress!, "/mcp"), AdditionalHeaders = new Dictionary<string, string> { ["Authorization"] = $"Bearer {key}" } }, http, ownsHttpClient: true);
        return McpClient.CreateAsync(transport, cancellationToken: Token);
    }

    private WebHost Host() => new(database, new() { ["Api:RequestsPerMinute"] = "100000" });
}
