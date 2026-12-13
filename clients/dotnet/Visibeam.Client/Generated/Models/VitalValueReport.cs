namespace Visibeam.Client;

public sealed record VitalValueReport
{
    public required Period Period { get; init; }

    public required IReadOnlyList<VitalValue> Items { get; init; }
}
