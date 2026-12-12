namespace Visibeam.Ingestion.Queueing;

public sealed class CollectorHealth
{
    private int _isStoreDown;

    public bool IsStoreDown => Volatile.Read(ref _isStoreDown) == 1;

    public bool MarkDown() => Interlocked.Exchange(ref _isStoreDown, 1) == 0;

    public bool MarkUp() => Interlocked.Exchange(ref _isStoreDown, 0) == 1;
}
