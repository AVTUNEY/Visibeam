using System.Globalization;
using Visibeam.Domain.Signals;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Signals;
using Visibeam.Storage.Tenancy;
using Visibeam.Testing;
using Visibeam.Web.Features.Schedules;

namespace Visibeam.Web.Tests.Signals;

[Trait("Category", "Docker")]
[Collection(SignalRuns.Name)]
public sealed class ReportRunTests(TestDatabase database)
{
    private const string Hostile = "/<script>alert(1)</script>\r\nBcc: everyone@example.test";

    [Fact]
    public async Task WeeklyReport_IsSentOnceAtTheLocalHourAroundTheClockChange()
    {
        await using var signals = await SignalCase.CreateAsync(database, "2026-03-24 12:00");
        await signals.Site.StoreAsync(
            signals.View("2026-03-22 22:59"), signals.View("2026-03-22 23:00"), signals.View("2026-03-29 21:59"), signals.View("2026-03-29 22:00"));
        await signals.AddScheduleAsync(ReportRhythm.Weekly, 8, "Europe/Berlin");

        await signals.RunAtAsync("2026-03-30 05:59:59");
        Assert.Empty(signals.Mail.To(signals.Address));
        await signals.RunAtAsync("2026-03-30 06:00");
        await signals.RunAtAsync("2026-03-30 07:00");

        var mail = Assert.Single(signals.Mail.To(signals.Address));
        Assert.Equal("Shop: your week", mail.Subject);
        Assert.Contains("Mar 23 – Mar 29 2026", mail.Text, StringComparison.Ordinal);
        Assert.Contains("Visitors: 2, +100%, was 1", mail.Text, StringComparison.Ordinal);
        var delivery = Assert.Single(await signals.DeliveriesAsync());
        Assert.Equal((TimeSpan.FromHours(167), true, 1), (delivery.PeriodUntil - delivery.PeriodFrom, delivery.IsScheduled, delivery.Recipients));
        await signals.RunAtAsync("2026-04-20 09:00");
        Assert.Contains("Apr 13 – Apr 19 2026", Assert.Single(signals.Mail.To(signals.Address).Skip(1)).Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TrackedText_IsEscapedAndCannotAddLinesOrHeaders()
    {
        await using var signals = await SignalCase.CreateAsync(database, "2026-07-01 12:00");
        var tenant = signals.Site.Tenant;
        await database.ExecuteAsync($"update sites set name = E'<b>Shop</b>\\r\\nBcc: x@example.test' where id = '{tenant.SiteId}'");
        await signals.Site.StoreAsync(signals.View("2026-06-24 12:00", Hostile));
        var schedule = await signals.AddScheduleAsync(ReportRhythm.Weekly, 8, "UTC");

        Assert.Equal(SendResult.Sent, await signals.Host.Get<ReportSender>().SendNowAsync(tenant.Access, tenant.SiteId, schedule.Id, CancellationToken.None));

        var mail = Assert.Single(signals.Mail.To(signals.Address));
        Assert.DoesNotContain("<script>", mail.Html, StringComparison.Ordinal);
        Assert.DoesNotContain("<b>", mail.Html, StringComparison.Ordinal);
        Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt;", mail.Html, StringComparison.Ordinal);
        Assert.Contains("- /<script>alert(1)</script> Bcc: everyone@example.test: 1, 100%", mail.Text, StringComparison.Ordinal);
        Assert.Equal("<b>Shop</b> Bcc: x@example.test: your week", mail.Subject);
        Assert.False(Assert.Single(await signals.DeliveriesAsync()).IsScheduled);
    }

    [Fact]
    public async Task Summary_HasTheHandCountedNumbersAndTheExplanation()
    {
        await using var signals = await SignalCase.CreateAsync(database, "2026-07-06 12:00", "ka");
        var language = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("de");
        await signals.Site.StoreAsync([.. Enumerable.Range(0, 30).Select(_ => signals.View("2026-07-01 12:00", "/offer")), .. Enumerable.Range(0, 5).Select(_ => signals.View("2026-06-24 12:00"))]);
        var schedule = await signals.AddScheduleAsync(ReportRhythm.Weekly, 8, "UTC");

        await signals.Host.Get<ReportSender>().SendNowAsync(signals.Site.Tenant.Access, signals.Site.Tenant.SiteId, schedule.Id, CancellationToken.None);

        var text = Assert.Single(signals.Mail.To(signals.Address)).Text;
        Assert.Contains("ვიზიტორები: 30, +500%, იყო 5", text, StringComparison.Ordinal);
        Assert.Contains("ვიზიტორები: ზრდა 25 (+500%), იყო 5, გახდა 30.", text, StringComparison.Ordinal);
        Assert.Contains("- /offer: 30, 100%", text, StringComparison.Ordinal);
        Assert.Contains("საქართველო: 30, 100%", text, StringComparison.Ordinal);
        Assert.Equal(language, CultureInfo.CurrentUICulture);
    }

    [Fact]
    public async Task ReportOfALink_CountsClicksAndHasNoPages()
    {
        await using var signals = await SignalCase.CreateAsync(database, "2026-07-13 12:00");
        var tenant = signals.Site.Tenant;
        await database.ExecuteAsync($"update sites set kind = 1, slug = '{tenant.SiteId:N}', destination = 'https://shop.example' where id = '{tenant.SiteId}'");
        await signals.Site.StoreAsync(signals.View("2026-07-08 12:00"));
        var schedule = await signals.AddScheduleAsync(ReportRhythm.Weekly, 8, "UTC");

        await signals.Host.Get<ReportSender>().SendNowAsync(tenant.Access, tenant.SiteId, schedule.Id, CancellationToken.None);

        var text = Assert.Single(signals.Mail.To(signals.Address)).Text;
        Assert.Contains("Clicks: 1", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Pages", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SendNow_NeedsARoleTheWorkspaceAndAMember()
    {
        await using var signals = await SignalCase.CreateAsync(database, "2026-08-03 12:00");
        var (tenant, stranger) = (signals.Site.Tenant, await database.CreateTenantAsync());
        var schedule = await signals.AddScheduleAsync(ReportRhythm.Monthly, 8, "UTC");
        var sender = signals.Host.Get<ReportSender>();

        Assert.Equal(SendResult.NotFound, await sender.SendNowAsync(stranger.Access, tenant.SiteId, schedule.Id, CancellationToken.None));
        signals.Mail.IsConfigured = false;
        Assert.Equal(SendResult.MailIsOff, await sender.SendNowAsync(tenant.Access, tenant.SiteId, schedule.Id, CancellationToken.None));
        signals.Mail.IsConfigured = true;
        await database.ExecuteAsync($"update report_schedules set recipients = array['{stranger.PersonId}'::uuid] where id = '{schedule.Id}'");
        Assert.Equal(SendResult.NobodyToSendTo, await sender.SendNowAsync(tenant.Access, tenant.SiteId, schedule.Id, CancellationToken.None));
        Assert.Equal(SendResult.NotAllowed, await sender.SendNowAsync(await ViewerAsync(tenant), tenant.SiteId, schedule.Id, CancellationToken.None));
        Assert.Empty(signals.Mail.To(signals.Address));
    }

    [Fact]
    public async Task Unsubscribing_StopsTheMail()
    {
        await using var signals = await SignalCase.CreateAsync(database, "2026-09-01 12:00");
        await signals.AddScheduleAsync(ReportRhythm.Weekly, 8, "UTC");
        await signals.RunAtAsync("2026-09-07 08:00");
        var link = Assert.Single(signals.Mail.To(signals.Address)).UnsubscribeUrl;

        Assert.True(await signals.Host.Get<SubscriptionService>().EndAsync(link[(link.LastIndexOf('/') + 1)..], CancellationToken.None));
        await signals.RunAtAsync("2026-09-14 08:00");

        Assert.Single(signals.Mail.To(signals.Address));
        Assert.Single(await signals.DeliveriesAsync());
    }

    private async Task<WorkspaceAccess> ViewerAsync(TestTenant tenant)
    {
        await database.ExecuteAsync($"update memberships set role = {(short)WorkspaceRole.Viewer} where person_id = '{tenant.PersonId}'");
        return (await database.Workspaces.FindAsync(tenant.PersonId, tenant.Access.Slug, CancellationToken.None))!;
    }
}
