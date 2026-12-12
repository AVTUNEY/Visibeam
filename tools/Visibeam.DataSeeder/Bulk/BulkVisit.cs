using System.Runtime.InteropServices;

namespace Visibeam.DataSeeder.Bulk;

[StructLayout(LayoutKind.Auto)]
internal struct BulkVisit
{
    public Guid Id;
    public int Session;
    public int Views;
    public int CustomEvents;
    public long StartedAt;
    public long EndedAt;
}
