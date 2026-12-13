using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Visibeam.Storage.Signals;
using Visibeam.Storage.Tenancy;
using Visibeam.Web.Features.Signals;

namespace Visibeam.Web.Tests.Signals;

public sealed class SignalWatcherTests
{
    [Fact]
    public async Task UnexpectedFault_DoesNotStopTheHost()
    {
        var database = new WebDataSource(new() { WebConnection = "Host=127.0.0.1" });
        await database.DisposeAsync();
        var clock = new FakeTimeProvider();
        var run = new SignalRun(new SignalDirectory(database, new(database)), null!, null!, null!, null!, new KeptMail(), clock, NullLogger<SignalRun>.Instance);
        using var watcher = new SignalWatcher(run, new(), clock, NullLogger<SignalWatcher>.Instance);

        await watcher.StartAsync(CancellationToken.None);
        for (var round = 0; round < 3; round++)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(200), TestContext.Current.CancellationToken);
            clock.Advance(TimeSpan.FromMinutes(1));
        }

        Assert.False(watcher.ExecuteTask!.IsCompleted);
        await watcher.StopAsync(CancellationToken.None);
    }
}
