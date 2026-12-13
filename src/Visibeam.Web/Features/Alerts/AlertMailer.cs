using Microsoft.Extensions.Localization;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Signals;
using Visibeam.Storage.Tenancy;
using Visibeam.Web.Features.Reports;
using Visibeam.Web.Features.Signals;
using Visibeam.Web.Mail;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Alerts;

public sealed class AlertMailer(TenantSessions sessions, MailPost post, TimeProvider clock, IStringLocalizer<Text> text)
{
    private const int MostRows = 10;

    public async Task SendAsync(WorkspaceAccess access, Guid ruleId, CancellationToken cancellationToken)
    {
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        var alerts = await AlertLedger.TakeUnsentAsync(session, ruleId, cancellationToken);
        var rule = await session.Configuration.AlertRules.FindAsync([ruleId], cancellationToken);
        if (alerts.Count == 0 || rule is null || await session.Configuration.Sites.FindAsync([rule.SiteId], cancellationToken) is not { } site)
        {
            return;
        }

        foreach (var member in await SignalMembers.OfAsync(session, rule.Recipients, cancellationToken))
        {
            await CultureScope.RunAsync(member.Culture, async () =>
            {
                var unsubscribe = await post.UnsubscribeAsync(new(SubscriptionKind.Alert, access.WorkspaceId, rule.Id, member.PersonId), cancellationToken);
                var document = Compose(access, site, alerts, unsubscribe);
                return await post.SendAsync(access, member, $"alert-{alerts[0].Id}", $"{site.Name}: {document.Title}", document, cancellationToken);
            });
        }

        var now = clock.GetUtcNow();
        foreach (var alert in alerts)
        {
            alert.NotifiedAt = now;
        }

        await session.CommitAsync(cancellationToken);
    }

    internal MailDocument Compose(WorkspaceAccess access, Site site, IReadOnlyList<Alert> alerts, MailLink unsubscribe)
    {
        var latest = alerts[^1];
        var zone = TimeZoneInfo.FindSystemTimeZoneById(latest.TimeZone);
        var words = new AlertWords(text, ReportFormats.In(zone, text), site.Kind);
        var day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(latest.WindowFrom, zone).DateTime);
        var report = new ReportAddress { Path = Paths.Overview(access.Slug, site.Id), Range = RangeSelection.Between(day, day) };
        return new(
            System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName,
            words.Rule(latest.Condition),
            text["AlertMailIntro", site.Name, zone.Id],
            new(text["OpenReport"], post.Link(report.Url)),
            text["AlertMailReason", site.Name],
            unsubscribe)
        {
            Figures =
            [
                .. alerts.TakeLast(MostRows).Reverse().Select(alert => new MailFigure(
                    words.Window(alert.Window(), alert.Unit), words.Value(alert.Metric, alert.Value), "", words.Expected(alert.Condition, alert.Normal()))),
            ],
        };
    }
}
