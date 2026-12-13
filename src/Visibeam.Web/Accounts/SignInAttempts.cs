using System.Net;
using System.Threading.RateLimiting;
using Visibeam.Web.Hosting;

namespace Visibeam.Web.Accounts;

public sealed class SignInAttempts : IDisposable
{
    public const int PerAddress = 10;
    public const int PerAccount = 30;

    private const int Segments = 5;

    private static readonly TimeSpan _addressWindow = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan _accountWindow = TimeSpan.FromMinutes(15);

    private readonly PartitionedRateLimiter<string> _addresses = Limiter<string>(PerAddress, _addressWindow);
    private readonly PartitionedRateLimiter<AttemptOwner> _owners = Limiter<AttemptOwner>(PerAccount, _accountWindow);

    public bool TryTake(IPAddress? address, AttemptOwner? owner = null)
    {
        using var byAddress = _addresses.AttemptAcquire(AddressKey.Of(address));
        if (!byAddress.IsAcquired || owner is not { } named)
        {
            return byAddress.IsAcquired;
        }

        using var byOwner = _owners.AttemptAcquire(named);
        return byOwner.IsAcquired;
    }

    public void Dispose()
    {
        _addresses.Dispose();
        _owners.Dispose();
    }

    private static PartitionedRateLimiter<T> Limiter<T>(int permits, TimeSpan window)
        where T : notnull => PartitionedRateLimiter.Create<T, T>(key =>
        RateLimitPartition.GetSlidingWindowLimiter(key, _ => new() { PermitLimit = permits, Window = window, SegmentsPerWindow = Segments }));
}
