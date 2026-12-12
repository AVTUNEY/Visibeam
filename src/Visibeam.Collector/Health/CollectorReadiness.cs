using Microsoft.Extensions.Diagnostics.HealthChecks;
using Visibeam.Ingestion;
using Visibeam.Ingestion.Queueing;

namespace Visibeam.Collector.Health;

internal sealed class CollectorReadiness(CollectionOptions options, CollectorHealth health) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        if (!CanWriteSpool())
        {
            return Task.FromResult(HealthCheckResult.Unhealthy("The spool directory cannot be written."));
        }

        if (HasSetAsideEvents())
        {
            return Task.FromResult(HealthCheckResult.Degraded("Some events were set aside and need an operator."));
        }

        return Task.FromResult(health.IsStoreDown
            ? HealthCheckResult.Degraded("The database is unavailable. Events are kept on disk.")
            : HealthCheckResult.Healthy());
    }

    private bool CanWriteSpool()
    {
        try
        {
            Directory.CreateDirectory(options.SpoolDirectory);
            var probe = Path.Combine(options.SpoolDirectory, $".probe-{Environment.ProcessId}");
            File.WriteAllText(probe, "");
            File.Delete(probe);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private bool HasSetAsideEvents() => HasFiles("rejected") || HasFiles("expired");

    private bool HasFiles(string folder)
    {
        var path = Path.Combine(options.SpoolDirectory, folder);
        return Directory.Exists(path) && Directory.EnumerateFiles(path).Any();
    }
}
