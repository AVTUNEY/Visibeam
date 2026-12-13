using Visibeam.Domain.Audiences;
using Visibeam.Storage.Audiences;
using Visibeam.Storage.Configuration;
using Visibeam.Web.Api.Contracts;

namespace Visibeam.Web.Api.Configuration;

internal static class Audiences
{
    public static async Task<IEnumerable<Audience>> ListAsync(HttpContext http, AudienceKind kind, AudienceService audiences) =>
        (await audiences.ListAsync(http.Site().Access, http.Site().Id, http.RequestAborted)).Where(audience => audience.Kind == kind);

    public static ApiProblem? Check(AudienceDefinition definition) => Filters.Invalid(definition.Fields, definition.Properties);

    public static async Task<IResult> SaveAsync(
        HttpContext http, Guid? id, AudienceKind kind, string name, AudienceDefinition definition, Func<Audience, object> map, AudienceService audiences)
    {
        var change = await audiences.SaveAsync(http.Site().Access, http.Site().Id, id, kind, name, definition, http.RequestAborted);
        return Saving.Answer(change.Problem, change.Audience, map, id is null ? StatusCodes.Status201Created : StatusCodes.Status200OK);
    }

    public static async Task<IResult> DeleteAsync(HttpContext http, Guid id, AudienceKind kind, AudienceService audiences) =>
        (await ListAsync(http, kind, audiences)).Any(audience => audience.Id == id)
            ? Saving.Done(await audiences.DeleteAsync(http.Site().Access, http.Site().Id, id, http.RequestAborted))
            : ApiProblems.NotFound;
}
