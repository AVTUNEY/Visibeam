namespace Visibeam.Client;

public sealed record ErrorPoint
{
    public required DateTimeOffset At { get; init; }

    public required long Occurrences { get; init; }

    public required long Visits { get; init; }
}
