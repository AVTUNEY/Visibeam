namespace Visibeam.Client;

public sealed record HeadlineComparison
{
    public required Period Period { get; init; }

    public required Period? ComparedPeriod { get; init; }

    public required HeadlineNumbers Now { get; init; }

    public required HeadlineNumbers? Before { get; init; }
}
