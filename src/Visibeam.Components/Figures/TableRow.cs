namespace Visibeam.Components.Figures;

public sealed record TableRow(IReadOnlyList<TableCell> Cells, double Fraction = 0);
