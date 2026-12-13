using Visibeam.Analytics.Sessions;

namespace Visibeam.Analytics.Recording;

public sealed record RecordingRow
{
    public required Guid VisitId { get; init; }

    public required Guid SessionId { get; init; }

    public required SessionVisitor Visitor { get; init; }

    public required DateTimeOffset StartedAt { get; init; }

    public required DateTimeOffset EndedAt { get; init; }

    public long Moments { get; init; }

    public long Pages { get; init; }

    public DateTimeOffset? FirstViewAt { get; init; }

    public string? FirstPath { get; init; }

    public string? Name { get; init; }

    public bool IsSaved { get; init; }

    public long Seconds => (long)(EndedAt - StartedAt).TotalSeconds;
}
