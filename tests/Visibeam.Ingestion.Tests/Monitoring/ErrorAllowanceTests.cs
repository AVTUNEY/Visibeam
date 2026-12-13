using Microsoft.Extensions.Time.Testing;
using Visibeam.Ingestion.Monitoring;

namespace Visibeam.Ingestion.Tests.Monitoring;

public sealed class ErrorAllowanceTests
{
    [Fact]
    public void TryTake_LimitsEachSiteByTheMinute()
    {
        var clock = new FakeTimeProvider(TestEvents.Now);
        var allowance = new ErrorAllowance(new() { ErrorsPerMinute = 2 }, clock);
        var (mine, other) = (Guid.NewGuid(), Guid.NewGuid());

        Assert.Equal([true, true, false], Enumerable.Range(0, 3).Select(_ => allowance.TryTake(mine)));
        Assert.True(allowance.TryTake(other));
        clock.Advance(TimeSpan.FromMinutes(1));
        Assert.True(allowance.TryTake(mine));
    }
}
