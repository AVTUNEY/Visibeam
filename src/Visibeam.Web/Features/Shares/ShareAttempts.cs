using System.Net;
using System.Threading.RateLimiting;
using Visibeam.Web.Hosting;

namespace Visibeam.Web.Features.Shares;

public sealed class ShareAttempts : IDisposable
{
    public const int MissesPerAddress = 60;
    public const int PasswordsPerAddress = 10;
    public const int PasswordsPerShare = 60;

    private const int Segments = 5;

    private static readonly TimeSpan _missWindow = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan _passwordWindow = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan _shareWindow = TimeSpan.FromMinutes(15);

    private readonly PartitionedRateLimiter<string> _misses = Limiter(MissesPerAddress, _missWindow);
    private readonly PartitionedRateLimiter<string> _passwords = Limiter(PasswordsPerAddress, _passwordWindow);
    private readonly PartitionedRateLimiter<string> _shares = Limiter(PasswordsPerShare, _shareWindow);

    public bool IsBlocked(IPAddress? address) => _misses.GetStatistics(AddressKey.Of(address)) is { CurrentAvailablePermits: 0 };

    public void Miss(IPAddress? address) => _misses.AttemptAcquire(AddressKey.Of(address)).Dispose();

    public bool TryPassword(IPAddress? address, string token)
    {
        using var byAddress = _passwords.AttemptAcquire(AddressKey.Of(address));
        if (!byAddress.IsAcquired)
        {
            return false;
        }

        using var byShare = _shares.AttemptAcquire(token);
        return byShare.IsAcquired;
    }

    public void Dispose()
    {
        _misses.Dispose();
        _passwords.Dispose();
        _shares.Dispose();
    }

    private static PartitionedRateLimiter<string> Limiter(int permits, TimeSpan window) => PartitionedRateLimiter.Create<string, string>(key =>
        RateLimitPartition.GetSlidingWindowLimiter(key, _ => new() { PermitLimit = permits, Window = window, SegmentsPerWindow = Segments }));
}
