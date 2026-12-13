using Microsoft.Extensions.Localization;
using Visibeam.Analytics.Explaining;
using Visibeam.Components.Formatting;
using Visibeam.Domain.Sites;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Reports;

public sealed class ExplanationWords(IStringLocalizer<Text> text, ReportFormat format)
{
    public IReadOnlyList<string> Sentences(Explanation explanation, SiteKind site)
    {
        var metric = text[MetricNames.Of(explanation.Metric, site)].Value;
        var (now, before) = (format.Number(explanation.Now), format.Number(explanation.Before));
        if (explanation.Before == 0)
        {
            return [text["ExplainNothingBefore", metric, now]];
        }

        var normal = format.Number((long)Math.Ceiling(explanation.NormalVariation));
        if (!explanation.HasMoved)
        {
            var steady = text["ExplainSteady", metric, before, now, normal].Value;
            return [steady, explanation.Causes.Count == 0 ? text["ExplainNothing"] : text["ExplainShifted"]];
        }

        var size = format.Change((double)explanation.Difference / explanation.Before);
        var moved = text[explanation.Difference > 0 ? "ExplainRose" : "ExplainFell", metric, format.Number(Math.Abs(explanation.Difference)), size, before, now].Value;
        return [moved, explanation.Causes.Count == 0 ? text["ExplainSpread"] : Largest(explanation)];
    }

    private string Largest(Explanation explanation)
    {
        var along = explanation.Causes.FirstOrDefault(static cause => cause.Share > 0);
        var cause = along ?? explanation.Causes[0];
        var (field, name) = (text[$"Field{cause.Field}"], new ValueNames(text).Of(cause.Field, cause.Value));
        return cause.Share switch
        {
            > 1 => text["ExplainOver", field, name, format.Difference(cause.Difference)],
            > 0 => text["ExplainLargest", field, name, format.Difference(cause.Difference), Share(cause)],
            _ => text["ExplainAgainst", field, name, format.Difference(cause.Difference)],
        };
    }

    public string Share(Cause cause) => cause.Share is { } share and >= 0 and <= 1 ? format.Percent(share) : "–";
}
