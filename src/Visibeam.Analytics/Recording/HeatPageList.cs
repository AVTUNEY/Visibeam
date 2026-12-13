namespace Visibeam.Analytics.Recording;

public sealed record HeatPageList(IReadOnlyList<HeatPage> Rows, long Total);
