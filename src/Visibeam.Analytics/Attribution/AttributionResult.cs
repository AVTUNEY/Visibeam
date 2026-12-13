namespace Visibeam.Analytics.Attribution;

public sealed record AttributionResult(long Conversions, long Visitors, long Visits, long Credited, IReadOnlyList<AttributionRow> Rows)
{
    public IEnumerable<AttributionRow> Of(AttributionSource source) => Rows.Where(row => row.Source == source);
}
