namespace Visibeam.Storage.Events;

internal static class VitalsTable
{
    private const string Columns = $"{PlacedColumns.Identity}, lcp, inp, cls, fcp, ttfb, {PlacedColumns.Context}";

    private static readonly StagedTable<PlacedEvent> _table = new("vitals", Columns, WriteRowAsync);

    public static Task WriteAsync(WriteScope scope, IReadOnlyList<PlacedEvent> events) =>
        _table.WriteAsync(scope, [.. events.Where(static placed => placed.Event.Vitals is not null)]);

    private static async Task WriteRowAsync(RowWriter row, PlacedEvent placed)
    {
        var vitals = placed.Event.Vitals!;
        await PlacedColumns.WriteIdentityAsync(row, placed);
        await row.WriteAsync(vitals.Lcp);
        await row.WriteAsync(vitals.Inp);
        await row.WriteAsync(vitals.Cls);
        await row.WriteAsync(vitals.Fcp);
        await row.WriteAsync(vitals.Ttfb);
        await PlacedColumns.WriteContextAsync(row, placed);
    }
}
