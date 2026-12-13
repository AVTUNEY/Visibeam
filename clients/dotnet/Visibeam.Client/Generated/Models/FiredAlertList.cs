namespace Visibeam.Client;

public sealed record FiredAlertList
{
    public required IReadOnlyList<FiredAlert> Items { get; init; }
}
