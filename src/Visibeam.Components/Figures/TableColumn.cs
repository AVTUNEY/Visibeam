namespace Visibeam.Components.Figures;

public sealed record TableColumn(string Text, bool IsNumber = false, string? SortHref = null, TableSort Sort = TableSort.None);
