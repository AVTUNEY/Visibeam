using Visibeam.Ingestion.Reporting;

namespace Visibeam.Ingestion.Tests.Queueing;

internal sealed class KeptReports : ICollectorReportStore
{
    public List<CollectorReport> Reports { get; } = [];

    public Task SaveAsync(CollectorReport report, CancellationToken cancellationToken)
    {
        lock (Reports)
        {
            Reports.Add(report);
        }

        return Task.CompletedTask;
    }
}
