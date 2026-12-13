using Visibeam.Components.Marks;

namespace Visibeam.Components.Figures;

public sealed record TableCell(
    string Text, string? Href = null, Mark? Mark = null, string? Detail = null, TableTrend Trend = TableTrend.None, bool IsQuiet = false,
    Controls.IconName? Icon = null);
