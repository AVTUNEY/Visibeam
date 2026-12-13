using Visibeam.Analytics.Recording;
using Visibeam.Analytics.Sessions;

namespace Visibeam.Web.Api.Contracts;

internal sealed record Replay(
    Guid VisitId,
    Guid SessionId,
    SessionVisitor Visitor,
    DateTimeOffset StartedAt,
    DateTimeOffset EndedAt,
    long Seconds,
    long Pages,
    string? FirstPath,
    string? Name,
    bool IsSaved)
{
    public static Replay Of(RecordingRow row) =>
        new(row.VisitId, row.SessionId, row.Visitor, row.StartedAt, row.EndedAt, row.Seconds, row.Pages, row.FirstPath, row.Name, row.IsSaved);
}
