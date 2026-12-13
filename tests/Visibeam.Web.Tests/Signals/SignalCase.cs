using System.Globalization;
using Microsoft.Extensions.Time.Testing;
using Visibeam.Domain.Signals;
using Visibeam.Ingestion.Events;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Signals;
using Visibeam.Testing;

namespace Visibeam.Web.Tests.Signals;

internal sealed class SignalCase : IAsyncDisposable
{
    private SignalCase(TestDatabase database, TestSite site, string address, string start)
    {
        Site = site;
        Address = address;
        Clock = new(Moment(start));
        Host = new(database, Clock, Mail);
        Other = new(database, Clock, Mail);
    }

    public TestSite Site { get; }

    public string Address { get; }

    public KeptMail Mail { get; } = new();

    public FakeTimeProvider Clock { get; }

    public SignalHost Host { get; }

    public SignalHost Other { get; }

    private AlertService Alerts => Host.Get<AlertService>();

    private ReportScheduleService Schedules => Host.Get<ReportScheduleService>();

    public static async Task<SignalCase> CreateAsync(TestDatabase database, string start, string? culture = null)
    {
        var site = await TestSite.CreateAsync(database);
        var address = $"{site.Tenant.PersonId:N}@example.test";
        var language = culture is null ? "null" : $"'{culture}'";
        await database.ExecuteAsync($"update people set email = '{address}', culture = {language} where id = '{site.Tenant.PersonId}'");
        return new(database, site, address, start);
    }

    public CollectedEvent View(string moment, string path = "/") => Site.Events.View(0, Guid.NewGuid(), path) with { OccurredAt = Moment(moment) };

    public async Task<AlertRule> AddRuleAsync(AlertTest test, double? threshold, AlertPeriod unit, string zone)
    {
        AlertCondition condition = new(AlertMetric.Visitors, null, test, threshold, unit);
        var problem = await Alerts.SaveAsync(Site.Tenant.Access, Site.Tenant.SiteId, null, new(condition, [Site.Tenant.PersonId]), TimeZoneInfo.FindSystemTimeZoneById(zone), CancellationToken.None);
        Assert.Equal(SignalProblem.None, problem);
        return (await Alerts.RulesAsync(Site.Tenant.Access, Site.Tenant.SiteId, CancellationToken.None))[^1];
    }

    public async Task<ReportSchedule> AddScheduleAsync(ReportRhythm rhythm, int hour, string zone)
    {
        var problem = await Schedules.SaveAsync(Site.Tenant.Access, Site.Tenant.SiteId, null, new(rhythm, hour, [Site.Tenant.PersonId]), TimeZoneInfo.FindSystemTimeZoneById(zone), CancellationToken.None);
        Assert.Equal(SignalProblem.None, problem);
        return (await Schedules.ListAsync(Site.Tenant.Access, Site.Tenant.SiteId, CancellationToken.None))[^1];
    }

    public async Task RunAtAsync(string moment)
    {
        Clock.SetUtcNow(Moment(moment));
        await Task.WhenAll(Host.RunAsync(), Other.RunAsync(), Host.RunAsync(), Other.RunAsync());
    }

    public async Task<IReadOnlyList<string>> FiredAsync() =>
    [
        .. (await Alerts.AlertsAsync(Site.Tenant.Access, Site.Tenant.SiteId, DateTimeOffset.MinValue, 100, CancellationToken.None))
            .Reverse().Select(static alert => $"{alert.WindowFrom.UtcDateTime:MM-dd HH:mm} {alert.WindowUntil.UtcDateTime:MM-dd HH:mm} {alert.Value}"),
    ];

    public Task<IReadOnlyList<ReportDelivery>> DeliveriesAsync() =>
        Schedules.DeliveriesAsync(Site.Tenant.Access, Site.Tenant.SiteId, 100, CancellationToken.None);

    public async ValueTask DisposeAsync()
    {
        await Host.DisposeAsync();
        await Other.DisposeAsync();
    }

    private static DateTimeOffset Moment(string text) => DateTimeOffset.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
}
