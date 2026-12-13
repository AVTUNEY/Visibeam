using System.Globalization;
using Microsoft.Extensions.Localization;
using Visibeam.Domain.Plans;
using Visibeam.Storage.Plans;
using Visibeam.Web.Features.Signals;
using Visibeam.Web.Mail;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Plans;

public sealed class UsageNotifier(UsageNotices notices, MailPost post, PlanWords words, IStringLocalizer<Text> text)
{
    public Task RunAsync(CancellationToken cancellationToken) => notices.SendDueAsync(SendAsync, cancellationToken);

    private async Task SendAsync(UsageNotice notice, CancellationToken cancellationToken)
    {
        foreach (var owner in notice.Owners)
        {
            await CultureScope.RunAsync(owner.Culture, async () =>
            {
                var id = $"usage-{notice.Access.WorkspaceId}-{notice.Usage.FirstDay:yyyyMM}-{notice.Level}";
                var document = Compose(notice);
                return await post.SendAsync(notice.Access, owner, id, $"{notice.Access.Name}: {document.Title}", document, cancellationToken);
            });
        }
    }

    private MailDocument Compose(UsageNotice notice)
    {
        var format = ReportFormats.In(TimeZoneInfo.Utc, text);
        var (plan, usage) = (notice.Plan, notice.Usage);
        var quota = plan.MonthlyEvents ?? usage.Total;
        return new(
            CultureInfo.CurrentUICulture.TwoLetterISOLanguageName,
            text[notice.Level == UsageLevel.Near ? "UsageMailNear" : "UsageMailReached"],
            text[notice.Level == UsageLevel.Near ? "UsageMailNearIntro" : "UsageMailReachedIntro", words.Name(plan.Code), format.Number(plan.GraceEvents)],
            new(text["PlanAndUsage"], post.Link(Paths.Plan(notice.Access.Slug))),
            text["UsageMailReason", notice.Access.Name],
            MailLink.None)
        {
            Figures =
            [
                new(text["EventsThisMonth"], format.Number(usage.Total), format.Percent((double)usage.Total / quota), text["OfLimit", format.Number(quota)]),
            ],
        };
    }
}
