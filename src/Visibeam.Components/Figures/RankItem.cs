using Visibeam.Components.Marks;

namespace Visibeam.Components.Figures;

public sealed record RankItem(string Label, string Value, string Share, double Fraction, string? Detail = null, string? Href = null, Mark? Mark = null)
{
    public string? Second { get; init; }

    public bool IsCurrent { get; init; }
}
