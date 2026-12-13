using Visibeam.Domain.Audiences;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Audiences;
using Visibeam.Web.Api.Contracts;
using Visibeam.Web.Api.Reports;

namespace Visibeam.Web.Api.Configuration;

internal static class CohortEndpoints
{
    public static void MapCohorts(this RouteGroupBuilder site)
    {
        var cohorts = site.MapGroup("/cohorts").WithTags("Cohorts");
        cohorts.MapGet("", ListAsync).WithName("listCohorts").Produces<Listing<Cohort>>();
        cohorts.MapGet("/{cohortId:guid}", FindAsync).WithName("getCohort").Produces<Cohort>();
        cohorts.MapPost("", static (CohortDraft draft, HttpContext http, AudienceService audiences) => SaveAsync(http, null, draft, audiences))
            .WithName("createCohort").Creates<Cohort>();
        cohorts.MapPut("/{cohortId:guid}", static (Guid cohortId, CohortDraft draft, HttpContext http, AudienceService audiences) => SaveAsync(http, cohortId, draft, audiences))
            .WithName("changeCohort").Produces<Cohort>();
        cohorts.MapDelete("/{cohortId:guid}", static (Guid cohortId, HttpContext http, AudienceService audiences) => Audiences.DeleteAsync(http, cohortId, AudienceKind.Cohort, audiences))
            .WithName("deleteCohort").Removes();
    }

    private static async Task<IResult> ListAsync(HttpContext http, AudienceService audiences) =>
        Results.Ok(new Listing<Cohort>([.. (await Audiences.ListAsync(http, AudienceKind.Cohort, audiences)).Select(Cohort.Of)]));

    private static async Task<IResult> FindAsync(Guid cohortId, HttpContext http, AudienceService audiences) =>
        (await Audiences.ListAsync(http, AudienceKind.Cohort, audiences)).FirstOrDefault(item => item.Id == cohortId) is { } found ? Results.Ok(Cohort.Of(found)) : ApiProblems.NotFound;

    private static async Task<IResult> SaveAsync(HttpContext http, Guid? cohortId, CohortDraft draft, AudienceService audiences)
    {
        if (RangeSelection.Parse(draft.Range) is null)
        {
            return ReportRules.Invalid("problem.Range", draft.Range);
        }

        var definition = new AudienceDefinition
        {
            Fields = draft.Filters ?? [],
            Properties = draft.Properties ?? [],
            MatchAny = draft.MatchAny,
            Action = draft.Action with { Value = draft.Action.Value.Trim() },
            Range = draft.Range,
        };
        return Audiences.Check(definition) is { } invalid
            ? invalid
            : await Audiences.SaveAsync(http, cohortId, AudienceKind.Cohort, draft.Name, definition, Cohort.Of, audiences);
    }
}
