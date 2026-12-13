namespace Visibeam.Ingestion.Reporting;

public interface ICollectorReportStore
{
    Task SaveAsync(CollectorReport report, CancellationToken cancellationToken);
}
