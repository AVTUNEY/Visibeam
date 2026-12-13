namespace Visibeam.Client;

public sealed record VitalPoint
{
    public required DateTimeOffset At { get; init; }

    public required VitalSpread Spread { get; init; }
}
