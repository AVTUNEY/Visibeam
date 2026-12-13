using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;
using Visibeam.Web.Api.Contracts;
using Visibeam.Web.Api.Reports;

namespace Visibeam.Web.Api.Configuration;

internal static class Saving
{
    public static IResult Answer<TProblem, TSaved>(TProblem problem, TSaved? saved, Func<TSaved, object> map, int status = StatusCodes.Status200OK)
        where TProblem : struct, Enum
        where TSaved : class => ApiProblems.Of(problem) is { } refused
        ? refused
        : saved is null ? ApiProblems.NotFound : Results.Json(map(saved), statusCode: status);

    public static IResult Done<TProblem>(TProblem problem)
        where TProblem : struct, Enum => ApiProblems.Of(problem) is { } refused ? refused : Results.NoContent();

    public static ApiProblem? ZoneOf(string? name, out TimeZoneInfo zone)
    {
        var found = name is null ? TimeZoneInfo.Utc : TimeZoneNames.Find(name);
        zone = found ?? TimeZoneInfo.Utc;
        return found is null ? ReportRules.Invalid("problem.Zone", name!) : null;
    }

    public static IReadOnlyCollection<Guid> Recipients(IReadOnlyList<Guid>? chosen, WorkspaceAccess access) =>
        chosen ?? (access.PersonId is { } owner ? [owner] : []);

    public static RouteHandlerBuilder Creates<T>(this RouteHandlerBuilder endpoint) => endpoint.Produces<T>(StatusCodes.Status201Created);

    public static RouteHandlerBuilder Removes(this RouteHandlerBuilder endpoint) => endpoint.Produces(StatusCodes.Status204NoContent);
}
