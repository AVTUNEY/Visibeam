namespace Visibeam.Storage.Shares;

public sealed class ShareSignal
{
    public event Action<Guid>? Changed;

    public void Raise(Guid shareId) => Changed?.Invoke(shareId);
}
