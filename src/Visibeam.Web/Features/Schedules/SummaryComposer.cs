using System.Globalization;
using Microsoft.Extensions.Localization;
using Visibeam.Analytics.Explaining;
using Visibeam.Components.Formatting;
using Visibeam.Domain.Reporting;
using Visibeam.Domain.Signals;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Tenancy;
using Visibeam.Web.Features.Reports;
using Visibeam.Web.Mail;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Schedules;

public sealed class SummaryComposer(MailPost post, IStringLocalizer<Text> text)
{
    public MailDocument Compose(WorkspaceAccess access, Site site, ReportRhythm rhythm, SummaryData data, MailLink unsubscribe)
    {
        var format = ReportFormats.In(data.Zone, text);
        var names = new ValueNames(text);
        var words = new ExplanationWords(text, format);
        var report = new ReportAddress { Path = Paths.Overview(access.Slug, site.Id), Range = RangeSelection.Between(data.First, data.Last) };
        return new(
            CultureInfo.CurrentUICulture.TwoLetterISOLanguageName,
            Title(site, rhythm),
            text["SummaryIntro", format.Span(data.Period), data.Zone.Id],
            new(text["OpenReport"], post.Link(report.Url)),
            text[$"SummaryReason{rhythm}", site.Name],
            unsubscribe)
        {
            Figures = Figures(site, data, format),
            StoryTitle = text["QuestionWhy"],
            Story = words.Sentences(data.Explanation, site.Kind),
            Lists =
            [
                .. data.Explanation.Causes.Count == 0 ? Array.Empty<MailList>() : [Movements(data.Explanation, words, names, format)],
                .. data.Lists.Select(list => new MailList(
                    text[list.Kind.ToString()],
                    text["Visitors"],
                    text["ShareHeader"],
                    text["NothingInPeriod"],
                    [
                        .. list.Rows.Select(row => new MailRow(
                            names.Of(list.Kind, row.Value),
                            format.Number(row.Visitors),
                            format.Percent(data.Now.Visitors == 0 ? 0 : Math.Min(1, (double)row.Visitors / data.Now.Visitors)))),
                    ])),
            ],
        };
    }

    public string Title(Site site, ReportRhythm rhythm) => text[$"SummaryTitle{rhythm}", site.Name];

    private MailList Movements(Explanation explanation, ExplanationWords words, ValueNames names, ReportFormat format) => new(
        text["WhyList"],
        text["Difference"],
        text["WhyShare"],
        "",
        [
            .. explanation.Causes.Select(cause => new MailRow(
                $"{text[$"Field{cause.Field}"]}: {names.Of(cause.Field, cause.Value)}", format.Difference(cause.Difference), words.Share(cause))),
        ]);

    private MailFigure[] Figures(Site site, SummaryData data, ReportFormat format)
    {
        var (now, before) = (data.Now, data.Before);
        return
        [
            Counted("Visitors", now.Visitors, before.Visitors),
            Counted(MetricNames.Views(site.Kind), now.Views, before.Views),
            Counted("Visits", now.Visits, before.Visits),
            new(text["BounceRate"], format.Percent(now.BounceRate), format.Points(now.BounceRate - before.BounceRate), Was(before.BounceRate, format.Percent(before.BounceRate))),
            new(
                text["VisitDuration"],
                format.Duration(now.AverageVisitSeconds),
                format.Change(HeadlineReadouts.ChangeOf(now.AverageVisitSeconds, before.AverageVisitSeconds)),
                Was(before.AverageVisitSeconds, format.Duration(before.AverageVisitSeconds))),
        ];

        MailFigure Counted(string key, long current, long earlier) =>
            new(text[key], format.Number(current), format.Change(HeadlineReadouts.ChangeOf(current, earlier)), Was(earlier, format.Number(earlier)));

        string Was(double? earlier, string value) => earlier is null ? text["NoComparison"] : text["ChangeFrom", value];
    }
}
