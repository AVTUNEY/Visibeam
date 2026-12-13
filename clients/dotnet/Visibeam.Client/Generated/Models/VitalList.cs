namespace Visibeam.Client;

public sealed record VitalList
{
    public required IReadOnlyList<VitalNumbers> Items { get; init; }
}
