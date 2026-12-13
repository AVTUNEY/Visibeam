namespace Visibeam.Client;

public sealed record ConversionPoint
{
    public required DateTimeOffset At { get; init; }

    public required long Entered { get; init; }

    public required long Converted { get; init; }
}
