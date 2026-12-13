namespace Visibeam.Components.Charts;

public sealed record JourneyBlock(string Name, string Value, double Fraction, string? Href = null)
{
    public bool IsEvent { get; init; }

    public bool IsCurrent { get; init; }

    public string? Description { get; init; }
}
