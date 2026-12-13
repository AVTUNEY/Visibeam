using Visibeam.Storage.Signals;
using Visibeam.Storage.Tenancy;
using Visibeam.Web.Features.Alerts;
using Visibeam.Web.Features.Plans;
using Visibeam.Web.Features.Schedules;
using Visibeam.Web.Mail;

namespace Visibeam.Web.Features.Signals;

public sealed partial class SignalRun(
    SignalDirectory directory, AlertChecker alerts, AlertMailer notices, ReportSender reports, UsageNotifier usage, IMailSender mail, TimeProvider clock, ILogger<SignalRun> logger)
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        await EachAsync(await directory.RulesToCheckAsync(clock.GetUtcNow(), cancellationToken), alerts.CheckAsync, cancellationToken);
        if (mail.IsConfigured)
        {
            await EachAsync(await directory.RulesToNotifyAsync(clock.GetUtcNow(), cancellationToken), notices.SendAsync, cancellationToken);
            await usage.RunAsync(cancellationToken);
        }

        await EachAsync(await directory.ReportsToSendAsync(clock.GetUtcNow(), cancellationToken), reports.SendDueAsync, cancellationToken);
    }

    private async Task EachAsync(IReadOnlyList<DueSignal> due, Func<WorkspaceAccess, Guid, CancellationToken, Task> work, CancellationToken cancellationToken)
    {
        foreach (var signal in due)
        {
            try
            {
                await work(signal.Access, signal.Id, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                SignalFailed(signal.Id, exception);
            }
        }
    }

    [LoggerMessage(3102, LogLevel.Warning, "The alert rule or scheduled report {Id} failed. It is tried again in a moment.")]
    private partial void SignalFailed(Guid id, Exception exception);
}
