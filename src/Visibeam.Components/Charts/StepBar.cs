namespace Visibeam.Components.Charts;

public sealed record StepBar(string Name, string Value, string Share, double Fraction)
{
    public string? Detail { get; init; }

    public string? Loss { get; init; }

    public string? Wait { get; init; }

    public bool IsEvent { get; init; }
}
