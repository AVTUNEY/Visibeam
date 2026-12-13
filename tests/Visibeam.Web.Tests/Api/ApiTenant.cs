using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Visibeam.Domain.Events;
using Visibeam.Storage.Keys;
using Visibeam.Testing;

namespace Visibeam.Web.Tests.Api;

internal sealed class ApiTenant(TestDatabase database, WebHost host, TestTenant tenant)
{
    public const string Marker = "Zanzibar";
    private const string Currency = "EUR";

    private readonly Dictionary<string, Guid> _ids = new(StringComparer.Ordinal);

    public TestTenant Tenant => tenant;

    public IReadOnlyDictionary<string, Guid> Ids => _ids;

    public static async Task<ApiTenant> CreateAsync(TestDatabase database, WebHost host)
    {
        var made = new ApiTenant(database, host, await database.CreateTenantAsync(Marker));
        await database.ExecuteAsync($"update people set display_name = '{Marker} person' where id = '{made.Tenant.PersonId}'");
        await made.CollectAsync();
        made._ids["workspaceId"] = made.Tenant.Access.WorkspaceId;
        made._ids["siteId"] = made.Tenant.SiteId;
        made._ids["sessionId"] = await made.FindAsync("select id from sessions where site_id = $site limit 1");
        made._ids["issueId"] = EventBuilder.IssueId(Marker);
        made._ids["occurrenceId"] = await made.FindAsync("select id from error_occurrences where site_id = $site limit 1");
        return made;
    }

    public async Task<string> KeyAsync(bool mayChange) => (await host.Services.GetRequiredService<KeyService>()
        .CreateAsync(tenant.PersonId, new("Walk", mayChange, [tenant.Access.WorkspaceId], null), CancellationToken.None)).Key!;

    public void Remember(string name, Guid id) => _ids[name] = id;

    public async Task SaveAsync(ApiCaller owner)
    {
        foreach (var (operation, name) in new[]
        {
            ("createGoal", "goalId"), ("createFunnel", "funnelId"), ("createSegment", "segmentId"), ("createCohort", "cohortId"), ("createNote", "noteId"),
            ("createBoard", "boardId"), ("createSiteShare", "shareId"), ("createAlertRule", "ruleId"), ("createSchedule", "scheduleId"),
        })
        {
            var answer = await owner.SendAsync(operation, _ids);
            Assert.True(answer.Status == HttpStatusCode.Created, $"{operation}: {answer.Status} {answer.Body}");
            _ids[name] = JsonDocument.Parse(answer.Body).RootElement.GetProperty("id").GetGuid();
        }
    }

    public Task<string> StateAsync() => database.ScalarAsync<string>(
        $"""
        select coalesce(string_agg(line, e'\n' order by line), '') from (
            select row_to_json(item)::text as line from (select id, name, domain, slug, destination, reset_requested_at, deleted_at from sites where workspace_id = '{tenant.Access.WorkspaceId}') as item
            union all select row_to_json(item)::text from (select * from audiences where workspace_id = '{tenant.Access.WorkspaceId}') as item
            union all select row_to_json(item)::text from (select * from annotations where workspace_id = '{tenant.Access.WorkspaceId}') as item
            union all select row_to_json(item)::text from (select * from saved_reports where workspace_id = '{tenant.Access.WorkspaceId}') as item
            union all select row_to_json(item)::text from (select * from boards where workspace_id = '{tenant.Access.WorkspaceId}') as item
            union all select row_to_json(item)::text from (select * from shares where workspace_id = '{tenant.Access.WorkspaceId}') as item
            union all select row_to_json(item)::text from (select * from alert_rules where workspace_id = '{tenant.Access.WorkspaceId}') as item
            union all select row_to_json(item)::text from (select * from report_schedules where workspace_id = '{tenant.Access.WorkspaceId}') as item
            union all select row_to_json(item)::text from (select * from error_issues where workspace_id = '{tenant.Access.WorkspaceId}') as item) as lines
        """);

    private Task<Guid> FindAsync(string sql) => database.ScalarAsync<Guid>(sql.Replace("$site", $"'{tenant.SiteId}'", StringComparison.Ordinal));

    private async Task CollectAsync()
    {
        var site = new TestSite(database, tenant);
        var start = (int)(TimeProvider.System.GetUtcNow() - EventBuilder.Start).TotalMinutes;
        await new RecordingBuilder(database, tenant).FillAsync(site.Events.View(start - 90, path: $"/{Marker}/recorded"));
        await site.StoreAsync(
            site.Events.View(start - 60, path: $"/{Marker}"),
            site.Events.Custom(start - 59, "signup") with { Properties = [new("plan", PropertyKind.Text, Marker)] },
            site.Events.Custom(start - 58, "purchase") with { Revenue = new(12.5m, Currency), Properties = [new("total", PropertyKind.Number, null, 12.5m)] },
            site.Events.Identify(start - 57, $"{Marker}-1", null, new EventProperty("tier", PropertyKind.Text, Marker)),
            site.Events.Error(start - 56, Marker),
            site.Events.Vitals(start - 55, new(1_200, 90, 0.05, 800, 200)),
            site.Events.View(start - 1, path: $"/{Marker}/now"));
    }
}
