namespace Visibeam.Analytics.Recording;

public sealed record ClickHeat(long Clicks, long Visits, IReadOnlyList<HeatSpot> Spots, IReadOnlyList<ClickedElement> Elements)
{
    public const int Columns = 100;
    public const int Rows = 1_000;
}
