namespace Visibeam.Client;

public sealed record RetentionReturn
{
    public required int DaysLater { get; init; }

    public required long Visitors { get; init; }
}
