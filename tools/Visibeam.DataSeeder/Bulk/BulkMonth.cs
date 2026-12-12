namespace Visibeam.DataSeeder.Bulk;

internal sealed class BulkMonth(DateOnly month)
{
    public DateOnly Month => month;

    public List<BulkSession> Sessions { get; } = [];

    public List<BulkVisit> Visits { get; } = [];

    public List<BulkEvent> Events { get; } = [];
}
