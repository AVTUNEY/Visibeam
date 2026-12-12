using System.Runtime.InteropServices;

namespace Visibeam.DataSeeder.Bulk;

[StructLayout(LayoutKind.Auto)]
internal struct BulkEvent
{
    public const byte NoAction = byte.MaxValue;

    public Guid Id;
    public long At;
    public int Session;
    public int Visit;
    public ushort Page;
    public byte Source;
    public byte Action;

    public readonly bool IsCustom => Action != NoAction;
}
