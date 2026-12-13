using Visibeam.Analytics.Conversions;
using Visibeam.Domain.Behaviour;
using Visibeam.Storage.SavedReports;
using Visibeam.Web.Api.Contracts;
using Visibeam.Web.Api.Reports;

namespace Visibeam.Web.Api.Configuration;

internal static class GoalEndpoints
{
    public static void MapGoals(this RouteGroupBuilder site)
    {
        var goals = site.MapGroup("/goals").WithTags("Goals");
        goals.MapGet("", static (HttpContext http, SavedReportService reports) => SavedReports.ListAsync(http, SavedReportKind.Goal, Goal.Of, reports))
            .WithName("listGoals").Produces<Listing<Goal>>();
        goals.MapPost("", static (GoalDraft draft, HttpContext http, SavedReportService reports) => SaveAsync(http, null, draft, reports)).WithName("createGoal").Creates<Goal>();
        var goal = goals.MapGroup("/{goalId:guid}");
        goal.MapGet("", static (Guid goalId, HttpContext http, SavedReportService reports) => SavedReports.FindAsync(http, goalId, SavedReportKind.Goal, Goal.Of, reports))
            .WithName("getGoal").Produces<Goal>();
        goal.MapPut("", static (Guid goalId, GoalDraft draft, HttpContext http, SavedReportService reports) => SaveAsync(http, goalId, draft, reports))
            .WithName("changeGoal").Produces<Goal>();
        goal.MapDelete("", static (Guid goalId, HttpContext http, SavedReportService reports) => SavedReports.DeleteAsync(http, goalId, SavedReportKind.Goal, reports))
            .WithName("deleteGoal").Removes();
        goal.MapConversion<NoChoices, Answer<GoalNumbers>>("/numbers", "getGoalNumbers", "goalId", SavedReportKind.Goal, static (report, _, goal) => ConversionReports.GoalAsync(report, goal));
        goal.MapConversion<UnitQuery, Series<ConversionPoint>>("/series", "getGoalSeries", "goalId", SavedReportKind.Goal, ConversionReports.GoalSeriesAsync);
        goal.MapConversion<ConversionQuery, Rows<GoalValue>>("/values", "getGoalValues", "goalId", SavedReportKind.Goal, ConversionReports.GoalValuesAsync);
    }

    private static Task<IResult> SaveAsync(HttpContext http, Guid? goalId, GoalDraft draft, SavedReportService reports) =>
        SavedReports.SaveAsync(http, goalId, SavedReportKind.Goal, draft.Name, SavedReportDefinition.Goal(draft.Step.ToStep()), Goal.Of, reports);
}
