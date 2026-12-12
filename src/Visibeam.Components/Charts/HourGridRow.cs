namespace Visibeam.Components.Charts;

public sealed record HourGridRow(string Day, string ShortDay, IReadOnlyList<HourGridCell> Cells);
