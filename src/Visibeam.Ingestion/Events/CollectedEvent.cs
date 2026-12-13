using Visibeam.Domain.Events;

namespace Visibeam.Ingestion.Events;

public sealed record CollectedEvent
{
    public required Guid Id { get; init; }

    public required Guid WorkspaceId { get; init; }

    public required Guid SiteId { get; init; }

    public required EventKind Kind { get; init; }

    public required DateTimeOffset OccurredAt { get; init; }

    public required Guid SessionKey { get; init; }

    public string? DistinctId { get; init; }

    public required VisitorDetails Visitor { get; init; }

    public required PageDetails Page { get; init; }

    public string? Name { get; init; }

    public string? Tag { get; init; }

    public IReadOnlyList<EventProperty> Properties { get; init; } = [];

    public RevenueAmount? Revenue { get; init; }

    public WebVitals? Vitals { get; init; }

    public ErrorReport? Error { get; init; }
}
