using System.Runtime.InteropServices;

namespace Visibeam.DataSeeder.Bulk;

[StructLayout(LayoutKind.Auto)]
internal struct BulkSession
{
    public Guid Id;
    public byte Site;
    public byte Client;
    public byte Screen;
    public byte Place;
    public long FirstAt;
    public long LastAt;
}
