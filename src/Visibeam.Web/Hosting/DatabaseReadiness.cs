using Microsoft.Extensions.Diagnostics.HealthChecks;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Web.Hosting;

internal sealed class DatabaseReadiness(WebDataSource database) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
        await database.IsReachableAsync(cancellationToken) ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy("The database is unavailable.");
}
