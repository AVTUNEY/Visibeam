using System.Globalization;
using Microsoft.Extensions.Localization;
using Visibeam.Components.Formatting;
using Visibeam.Domain.Plans;
using Visibeam.Storage.Plans;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Plans;

public sealed class PlanWords(PlanCatalogue catalogue, IStringLocalizer<Text> text)
{
    public string Name(string code) =>
        catalogue.Name(code, CultureInfo.CurrentUICulture.TwoLetterISOLanguageName) ?? (code == Plan.Unlimited ? text["PlanUnlimited"].Value : code);

    public string Price(string code) => catalogue.Price(code) is { Length: > 0 } price ? price : "–";

    public string Limit(long? limit, ReportFormat format) => limit is { } most ? format.Number(most) : text["NoLimit"];

    public string Kept(int? days, ReportFormat format) => days is { } most ? text["DaysKept", format.Number(most)] : text["NoLimit"];

    public string? Notice(PlanOverview overview, ReportFormat format)
    {
        if (overview.Standing is { State: BillingState.PastDue } standing)
        {
            return standing.LimitedFrom is { } from ? text["PlanPastDueFrom", format.Date(format.LocalDate(from))].Value : text["PlanPastDue"].Value;
        }

        var level = overview.Usage.LevelFor(overview.Standing.Plan);
        return overview.Standing.Plan.MonthlyEvents is not { } quota || level == UsageLevel.Fine
            ? null
            : text[$"Usage{level}", format.Percent((double)overview.Usage.Total / quota), format.Date(overview.Usage.NextMonth)].Value;
    }
}
