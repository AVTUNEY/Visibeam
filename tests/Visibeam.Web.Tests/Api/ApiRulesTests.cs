using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Visibeam.Storage.Annotations;
using Visibeam.Storage.Audiences;
using Visibeam.Storage.Boards;
using Visibeam.Storage.Keys;
using Visibeam.Storage.Monitoring;
using Visibeam.Storage.SavedReports;
using Visibeam.Storage.Shares;
using Visibeam.Storage.Signals;
using Visibeam.Storage.Sites;
using Visibeam.Testing;
using Visibeam.Web.Api;
using Visibeam.Web.Features.Schedules;

namespace Visibeam.Web.Tests.Api;

[Trait("Category", "Docker")]
public sealed class ApiRulesTests(TestDatabase database)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task TooManyRequests_AreRefusedPerKeyWithATimeToWait()
    {
        await using var host = new WebHost(database, new() { ["Api:RequestsPerMinute"] = "3" });
        var (first, second) = (await KeyAsync(host), await KeyAsync(host));
        for (var request = 0; request < 3; request++)
        {
            Assert.Equal(HttpStatusCode.OK, (await SendAsync(host, first, HttpMethod.Get, "/workspaces")).StatusCode);
        }

        using var refused = await SendAsync(host, first, HttpMethod.Get, "/workspaces");

        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
        Assert.InRange(refused.Headers.RetryAfter!.Delta!.Value.TotalSeconds, 1, 60);
        Assert.Equal("application/problem+json", refused.Content.Headers.ContentType!.MediaType);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(host, second, HttpMethod.Get, "/workspaces")).StatusCode);
    }

    [Theory]
    [InlineData("GET", "/nothing", null, HttpStatusCode.NotFound, "noSuchAddress")]
    [InlineData("PATCH", "/workspaces", null, HttpStatusCode.MethodNotAllowed, "noSuchMethod")]
    [InlineData("POST", "/workspaces/{0}/sites", "{", HttpStatusCode.BadRequest, "invalidRequest")]
    [InlineData("POST", "/workspaces/{0}/sites", "{}", HttpStatusCode.BadRequest, "invalidRequest")]
    [InlineData("POST", "/workspaces/{0}/sites", "{\"name\":null,\"domain\":\"a.example\"}", HttpStatusCode.BadRequest, "invalidRequest")]
    [InlineData("POST", "/workspaces/{0}/sites", "{\"name\":\"\",\"domain\":\"a.example\"}", HttpStatusCode.BadRequest, "nameRequired")]
    [InlineData("POST", "/workspaces/{0}/sites", "{\"name\":\"A\",\"domain\":\"not a domain\"}", HttpStatusCode.BadRequest, "invalidDomain")]
    [InlineData("POST", "/workspaces/{0}/sites", "{\"name\":\"a\\u0000b\",\"domain\":\"a.example\"}", HttpStatusCode.BadRequest, "invalidRequest")]
    [InlineData("POST", "/workspaces/{0}/boards", "{\"name\":\"A\",\"parts\":[{\"kind\":\"poem\"}]}", HttpStatusCode.BadRequest, "invalidRequest")]
    [InlineData("POST", "/workspaces/{0}/boards", "{\"name\":\"A\",\"parts\":[{\"kind\":\"chart\"}]}", HttpStatusCode.BadRequest, "partIncomplete")]
    public async Task EveryFailure_IsAProblemWithACode(string method, string path, string? body, HttpStatusCode expected, string code)
    {
        await using var host = new WebHost(database);
        var tenant = await database.CreateTenantAsync();

        using var answer = await SendAsync(host, await KeyAsync(host, tenant), new(method), path.Replace("{0}", $"{tenant.Access.WorkspaceId}", StringComparison.Ordinal), body);

        Assert.Equal((expected, "application/problem+json"), (answer.StatusCode, answer.Content.Headers.ContentType?.MediaType));
        Assert.Equal(code, (string)JsonNode.Parse(await answer.Content.ReadAsStringAsync(Token))!["code"]!);
    }

    [Fact]
    public async Task Board_ThatChangedInBetween_IsNotOverwritten()
    {
        await using var host = new WebHost(database);
        var tenant = await database.CreateTenantAsync();
        var key = await KeyAsync(host, tenant);
        var boards = $"/workspaces/{tenant.Access.WorkspaceId}/boards";
        var board = await ReadAsync(await SendAsync(host, key, HttpMethod.Post, boards, """{"name":"First"}"""));
        var edit = $$"""{"name":"Second","parts":[],"basedOn":"{{board["updatedAt"]}}"}""";

        using var saved = await SendAsync(host, key, HttpMethod.Put, $"{boards}/{board["id"]}", edit);
        using var late = await SendAsync(host, key, HttpMethod.Put, $"{boards}/{board["id"]}", edit);

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.Conflict), (saved.StatusCode, late.StatusCode));
        Assert.Equal("Second", (string)(await ReadAsync(await SendAsync(host, key, HttpMethod.Get, $"{boards}/{board["id"]}")))["name"]!);
    }

    [Fact]
    public async Task Viewer_WithAKeyThatMayChange_StillChangesNothing()
    {
        await using var host = new WebHost(database);
        var tenant = await database.CreateTenantAsync();
        var key = await KeyAsync(host, tenant);
        await database.ExecuteAsync($"update memberships set role = 1 where person_id = '{tenant.PersonId}'");

        using var created = await SendAsync(host, key, HttpMethod.Post, $"/workspaces/{tenant.Access.WorkspaceId}/sites", """{"name":"A","domain":"a.example"}""");
        using var shares = await SendAsync(host, key, HttpMethod.Get, $"/sites/{tenant.SiteId}/shares");

        Assert.Equal((HttpStatusCode.Forbidden, HttpStatusCode.Forbidden), (created.StatusCode, shares.StatusCode));
        Assert.Equal(1L, await database.ScalarAsync<long>($"select count(*) from sites where workspace_id = '{tenant.Access.WorkspaceId}'"));
    }

    [Fact]
    public void EveryProblemOfAService_HasAText()
    {
        Type[] services =
        [
            typeof(SiteProblem), typeof(TrackedAddressProblem), typeof(AudienceProblem), typeof(AnnotationProblem), typeof(SavedReportProblem), typeof(BoardProblem),
            typeof(ShareProblem), typeof(SignalProblem), typeof(IssueChange), typeof(SendResult),
        ];

        Assert.DoesNotContain(services.SelectMany(Enum.GetNames).Except(["None", "Done", "Sent"]), static name => ApiTexts.Find($"problem.{name}") is null);
    }

    private static async Task<JsonNode> ReadAsync(HttpResponseMessage answer) => JsonNode.Parse(await answer.Content.ReadAsStringAsync(Token))!;

    private static async Task<HttpResponseMessage> SendAsync(WebHost host, string key, HttpMethod method, string path, string? body = null)
    {
        using var request = new HttpRequestMessage(method, $"/api/v1{path}");
        request.Headers.Add("Authorization", $"Bearer {key}");
        request.Content = body is null ? null : new StringContent(body, System.Text.Encoding.UTF8, "application/json");
        return await host.CreateVisitor().SendAsync(request, Token);
    }

    private async Task<string> KeyAsync(WebHost host, TestTenant? tenant = null)
    {
        var owner = tenant ?? await database.CreateTenantAsync();
        return (await host.Services.GetRequiredService<KeyService>().CreateAsync(owner.PersonId, new("Rules", true, [owner.Access.WorkspaceId], null), Token)).Key!;
    }
}
