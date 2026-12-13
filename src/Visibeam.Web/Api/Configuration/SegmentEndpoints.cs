using Visibeam.Domain.Audiences;
using Visibeam.Storage.Audiences;
using Visibeam.Web.Api.Contracts;

namespace Visibeam.Web.Api.Configuration;

internal static class SegmentEndpoints
{
    public static void MapSegments(this RouteGroupBuilder site)
    {
        var segments = site.MapGroup("/segments").WithTags("Segments");
        segments.MapGet("", ListAsync).WithName("listSegments").Produces<Listing<Segment>>();
        segments.MapGet("/{segmentId:guid}", FindAsync).WithName("getSegment").Produces<Segment>();
        segments.MapPost("", static (SegmentDraft draft, HttpContext http, AudienceService audiences) => SaveAsync(http, null, draft, audiences))
            .WithName("createSegment").Creates<Segment>();
        segments.MapPut("/{segmentId:guid}", static (Guid segmentId, SegmentDraft draft, HttpContext http, AudienceService audiences) => SaveAsync(http, segmentId, draft, audiences))
            .WithName("changeSegment").Produces<Segment>();
        segments.MapDelete("/{segmentId:guid}", static (Guid segmentId, HttpContext http, AudienceService audiences) => Audiences.DeleteAsync(http, segmentId, AudienceKind.Segment, audiences))
            .WithName("deleteSegment").Removes();
    }

    private static async Task<IResult> ListAsync(HttpContext http, AudienceService audiences) =>
        Results.Ok(new Listing<Segment>([.. (await Audiences.ListAsync(http, AudienceKind.Segment, audiences)).Select(Segment.Of)]));

    private static async Task<IResult> FindAsync(Guid segmentId, HttpContext http, AudienceService audiences) =>
        (await Audiences.ListAsync(http, AudienceKind.Segment, audiences)).FirstOrDefault(item => item.Id == segmentId) is { } found ? Results.Ok(Segment.Of(found)) : ApiProblems.NotFound;

    private static async Task<IResult> SaveAsync(HttpContext http, Guid? segmentId, SegmentDraft draft, AudienceService audiences)
    {
        var definition = new AudienceDefinition { Fields = draft.Filters ?? [], Properties = draft.Properties ?? [], MatchAny = draft.MatchAny };
        return Audiences.Check(definition) is { } invalid
            ? invalid
            : await Audiences.SaveAsync(http, segmentId, AudienceKind.Segment, draft.Name, definition, Segment.Of, audiences);
    }
}
