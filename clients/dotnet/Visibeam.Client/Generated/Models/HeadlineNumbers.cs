namespace Visibeam.Client;

public sealed record HeadlineNumbers
{
    public required long Visitors { get; init; }

    public required long Visits { get; init; }

    public required long Views { get; init; }

    public required long Bounces { get; init; }

    public required double? BounceRate { get; init; }

    public required double? VisitSeconds { get; init; }

    public required double? ViewsPerVisit { get; init; }
}
