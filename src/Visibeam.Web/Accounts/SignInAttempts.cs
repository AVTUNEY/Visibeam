using System.Net;
using System.Threading.RateLimiting;

namespace Visibeam.Web.Accounts;

public sealed class SignInAttempts : IDisposable
{
    public const int PerAddress = 10;
    public const int PerAccount = 30;

    private const int LongestAccount = 254;
    private const int Segments = 5;

    private static readonly TimeSpan _addressWindow = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan _accountWindow = TimeSpan.FromMinutes(15);

    private readonly PartitionedRateLimiter<string> _addresses = Limiter(PerAddress, _addressWindow);
    private readonly PartitionedRateLimiter<string> _accounts = Limiter(PerAccount, _accountWindow);

    public bool TryTake(IPAddress? address, string? email = null)
    {
        using var byAddress = _addresses.AttemptAcquire($"{address}");
        if (!byAddress.IsAcquired || string.IsNullOrWhiteSpace(email))
        {
            return byAddress.IsAcquired;
        }

        var account = email.Trim().ToLowerInvariant();
        using var byAccount = _accounts.AttemptAcquire(account.Length > LongestAccount ? account[..LongestAccount] : account);
        return byAccount.IsAcquired;
    }

    public void Dispose()
    {
        _addresses.Dispose();
        _accounts.Dispose();
    }

    private static PartitionedRateLimiter<string> Limiter(int permits, TimeSpan window) => PartitionedRateLimiter.Create<string, string>(key =>
        RateLimitPartition.GetSlidingWindowLimiter(key, _ => new() { PermitLimit = permits, Window = window, SegmentsPerWindow = Segments }));
}
