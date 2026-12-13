using Visibeam.Domain.Monitoring;

namespace Visibeam.Ingestion.Events;

public sealed record ErrorReport
{
    public required Guid IssueId { get; init; }

    public required string Name { get; init; }

    public required string Message { get; init; }

    public string? Stack { get; init; }

    public IReadOnlyList<ErrorFrame> Frames { get; init; } = [];

    public IReadOnlyList<ErrorTag> Tags { get; init; } = [];

    public bool IsHandled { get; init; }

    public string? Release { get; init; }

    public string? Environment { get; init; }
}
