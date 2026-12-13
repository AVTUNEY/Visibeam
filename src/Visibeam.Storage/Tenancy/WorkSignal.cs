namespace Visibeam.Storage.Tenancy;

public sealed class WorkSignal<TWork> : IDisposable
{
    private readonly SemaphoreSlim _requests = new(0, 1);
    private readonly Lock _lock = new();

    public void Wake()
    {
        lock (_lock)
        {
            if (_requests.CurrentCount == 0)
            {
                _requests.Release();
            }
        }
    }

    public void Dispose() => _requests.Dispose();

    internal Task WaitAsync(TimeSpan limit, CancellationToken cancellationToken) => _requests.WaitAsync(limit, cancellationToken);
}
