using Visibeam.Domain.Signals;
using Visibeam.Storage.Signals;
using Visibeam.Testing;

namespace Visibeam.Web.Tests.Signals;

[Trait("Category", "Docker")]
[Collection(SignalRuns.Name)]
public sealed class AlertRunTests(TestDatabase database)
{
    private const string NewYork = "America/New_York";

    [Fact]
    public async Task HourlyRule_FiresOncePerHourOnTheDayTheClockSkipsAnHour()
    {
        await using var signals = await SignalCase.CreateAsync(database, "2026-03-08 06:20");
        await signals.Site.StoreAsync(signals.View("2026-03-07 12:00"), signals.View("2026-03-08 06:40"), signals.View("2026-03-08 07:10"));
        await signals.AddRuleAsync(AlertTest.Above, 0, AlertPeriod.Hour, NewYork);

        await signals.RunAtAsync("2026-03-08 07:04:59");
        Assert.Empty(await signals.FiredAsync());
        await signals.RunAtAsync("2026-03-08 07:05");
        Assert.Equal(["03-08 06:00 03-08 07:00 1"], await signals.FiredAsync());
        await signals.RunAtAsync("2026-03-08 10:05");
        await signals.RunAtAsync("2026-03-08 10:30");

        Assert.Equal(["03-08 06:00 03-08 07:00 1", "03-08 07:00 03-08 08:00 1"], await signals.FiredAsync());
        Assert.Equal(2, signals.Mail.To(signals.Address).Count());
        Assert.Matches("Sun Mar 8, 3:00.AM – 4:00.AM: 1", signals.Mail.To(signals.Address).Last().Text);
    }

    [Fact]
    public async Task HourlyRule_FiresForBothHoursThatTheClockRepeats()
    {
        await using var signals = await SignalCase.CreateAsync(database, "2026-11-01 05:01");
        await signals.Site.StoreAsync(signals.View("2026-10-30 12:00"), signals.View("2026-11-01 05:30"), signals.View("2026-11-01 06:30"));
        await signals.AddRuleAsync(AlertTest.Above, 0, AlertPeriod.Hour, NewYork);

        await signals.RunAtAsync("2026-11-01 12:00");

        Assert.Equal(["11-01 05:00 11-01 06:00 1", "11-01 06:00 11-01 07:00 1"], await signals.FiredAsync());
        Assert.Single(signals.Mail.To(signals.Address));
    }

    [Fact]
    public async Task DailyRule_CountsAllTwentyFiveHours()
    {
        await using var signals = await SignalCase.CreateAsync(database, "2026-10-25 08:00");
        await signals.Site.StoreAsync(
            signals.View("2026-10-20 12:00"), signals.View("2026-10-24 22:30"), signals.View("2026-10-25 10:00"), signals.View("2026-10-25 22:30"), signals.View("2026-10-25 23:00"));
        await signals.AddRuleAsync(AlertTest.Above, 2, AlertPeriod.Day, "Europe/Berlin");

        await signals.RunAtAsync("2026-10-25 23:04");
        Assert.Empty(await signals.FiredAsync());
        await signals.RunAtAsync("2026-10-25 23:05");

        Assert.Equal(["10-24 22:00 10-25 23:00 3"], await signals.FiredAsync());
    }

    [Fact]
    public async Task Rules_AndReportsWaitUntilAMovingSiteIsComplete()
    {
        await using var signals = await SignalCase.CreateAsync(database, "2026-05-04 08:00");
        await signals.Site.StoreAsync(signals.View("2026-05-01 12:00"), signals.View("2026-05-04 09:00"), signals.View("2026-05-04 09:30"));
        await signals.AddRuleAsync(AlertTest.Below, 1, AlertPeriod.Day, "UTC");
        await signals.AddRuleAsync(AlertTest.Above, 1, AlertPeriod.Day, "UTC");
        await signals.AddScheduleAsync(ReportRhythm.Weekly, 8, "UTC");
        var site = signals.Site.Tenant.SiteId;
        await database.ExecuteAsync($"update sites set moved_from = gen_random_uuid(), moved_at = now() where id = '{site}'");

        await signals.RunAtAsync("2026-05-05 08:00");
        Assert.Empty(await signals.FiredAsync());
        await signals.RunAtAsync("2026-05-11 08:00");
        Assert.Empty(signals.Mail.To(signals.Address));

        await database.ExecuteAsync($"update sites set moved_from = null, moved_at = null where id = '{site}'");
        await signals.RunAtAsync("2026-05-11 08:05");

        Assert.Contains("05-04 00:00 05-05 00:00 2", await signals.FiredAsync());
        Assert.DoesNotContain("05-04 00:00 05-05 00:00 0", await signals.FiredAsync());
        Assert.Contains(signals.Mail.To(signals.Address), static mail => mail.Text.Contains("Visitors: 2", StringComparison.Ordinal));
    }

    [Fact]
    public async Task PausedRule_AndDeletedSiteStaySilent()
    {
        await using var signals = await SignalCase.CreateAsync(database, "2026-05-04 08:00");
        await signals.Site.StoreAsync(signals.View("2026-05-01 12:00"));
        var tenant = signals.Site.Tenant;
        var rule = await signals.AddRuleAsync(AlertTest.Below, 5, AlertPeriod.Day, "UTC");
        var alerts = signals.Host.Get<AlertService>();

        await alerts.PauseAsync(tenant.Access, tenant.SiteId, rule.Id, true, CancellationToken.None);
        await signals.RunAtAsync("2026-05-06 08:00");
        Assert.Empty(await signals.FiredAsync());
        await alerts.PauseAsync(tenant.Access, tenant.SiteId, rule.Id, false, CancellationToken.None);
        await signals.RunAtAsync("2026-05-07 08:00");
        Assert.Equal(["05-06 00:00 05-07 00:00 0"], await signals.FiredAsync());
        await database.ExecuteAsync($"update sites set deleted_at = now() where id = '{tenant.SiteId}'");
        await signals.RunAtAsync("2026-05-09 08:00");

        Assert.Single(await signals.FiredAsync());
    }

    [Fact]
    public async Task Mail_IsTriedAgainAfterAFailureAndNeverSentTwice()
    {
        await using var signals = await SignalCase.CreateAsync(database, "2026-06-01 08:00", "ka");
        await signals.Site.StoreAsync(signals.View("2026-05-20 12:00"), signals.View("2026-06-01 12:00"));
        await signals.AddRuleAsync(AlertTest.Above, 0, AlertPeriod.Day, "UTC");

        signals.Mail.IsBroken = true;
        await signals.RunAtAsync("2026-06-02 00:06");
        Assert.Single(await signals.FiredAsync());
        signals.Mail.IsBroken = false;
        await signals.RunAtAsync("2026-06-02 00:07");
        await signals.RunAtAsync("2026-06-02 00:08");

        var mail = Assert.Single(signals.Mail.To(signals.Address));
        Assert.Equal("Shop: ვიზიტორები: 0-ზე მეტი, დღეში", mail.Subject);
        Assert.Contains("lang=\"ka\"", mail.Html, StringComparison.Ordinal);
        Assert.Contains($"https://stats.example/w/{signals.Site.Tenant.Access.Slug}/{signals.Site.Tenant.SiteId}?range=2026-06-01..2026-06-01", mail.Text, StringComparison.Ordinal);
    }
}
