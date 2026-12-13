using Visibeam.Domain.Signals;
using Visibeam.Storage.Signals;
using Visibeam.Testing;

namespace Visibeam.Storage.Tests.Signals;

public sealed class SubscriptionTests(TestDatabase database)
{
    private readonly SubscriptionService _subscriptions = new(database.Web, database.Sessions);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Token_EndsOnlyTheSubscriptionItNames()
    {
        var tenant = await database.CreateTenantAsync();
        var schedules = new ReportScheduleService(database.Sessions, TimeProvider.System);
        for (var index = 0; index < 2; index++)
        {
            await schedules.SaveAsync(tenant.Access, tenant.SiteId, null, new(ReportRhythm.Weekly, 8, [tenant.PersonId]), TimeZoneInfo.Utc, Token);
        }

        var saved = await schedules.ListAsync(tenant.Access, tenant.SiteId, Token);
        var token = await _subscriptions.TokenAsync(new(SubscriptionKind.Report, tenant.Access.WorkspaceId, saved[0].Id, tenant.PersonId), Token);

        Assert.Equal(new SubscriptionState(SubscriptionKind.Report, "Shop", true), await _subscriptions.FindAsync(token, Token));
        Assert.True(await _subscriptions.EndAsync(token, Token));
        Assert.True(await _subscriptions.EndAsync(token, Token));
        Assert.False((await _subscriptions.FindAsync(token, Token))!.IsActive);
        Assert.Equal([0, 1], (await schedules.ListAsync(tenant.Access, tenant.SiteId, Token)).Select(static schedule => schedule.Recipients.Length));
    }

    [Fact]
    public async Task Token_WorksAfterTheSiteMovedToAnotherWorkspace()
    {
        var tenant = await database.CreateTenantAsync();
        var destination = await database.CreateTenantAsync();
        var schedules = new ReportScheduleService(database.Sessions, TimeProvider.System);
        await schedules.SaveAsync(tenant.Access, tenant.SiteId, null, new(ReportRhythm.Weekly, 8, [tenant.PersonId]), TimeZoneInfo.Utc, Token);
        var saved = Assert.Single(await schedules.ListAsync(tenant.Access, tenant.SiteId, Token));
        var token = await _subscriptions.TokenAsync(new(SubscriptionKind.Report, tenant.Access.WorkspaceId, saved.Id, tenant.PersonId), Token);
        foreach (var table in new[] { "sites", "report_schedules" })
        {
            await database.ExecuteAsync($"update {table} set workspace_id = '{destination.Access.WorkspaceId}' where {(table == "sites" ? "id" : "site_id")} = '{tenant.SiteId}'");
        }

        Assert.True(await _subscriptions.EndAsync(token, Token));

        Assert.Empty(Assert.Single(await schedules.ListAsync(destination.Access, tenant.SiteId, Token)).Recipients);
    }

    [Fact]
    public void ChangedTokens_AreRefused()
    {
        byte[] key = [1, 2, 3];
        var subscription = new Subscription(SubscriptionKind.Alert, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var token = SubscriptionTokens.Create(subscription, key);

        Assert.Equal(subscription, SubscriptionTokens.Read(token, key));
        Assert.Null(SubscriptionTokens.Read(token, [1, 2, 4]));
        Assert.All(
            Enumerable.Range(0, token.Length - 1),
            index => Assert.Null(SubscriptionTokens.Read($"{token[..index]}{(token[index] == 'A' ? 'B' : 'A')}{token[(index + 1)..]}", key)));
        Assert.All(["", "x", token + "A", token[1..], new string('*', token.Length)], text => Assert.Null(SubscriptionTokens.Read(text, key)));
    }
}
