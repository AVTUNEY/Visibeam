using Npgsql;
using Visibeam.Domain.Reporting;
using Visibeam.Load.Measuring;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Load.Reports;

internal sealed class OverviewLoad(TenantSessions sessions, WorkspaceAccess access, int runs, TimeProvider clock)
{
    private const int WarmUpRuns = 2;

    public static async Task<int> RunAsync(LoadSettings settings, CancellationToken cancellationToken)
    {
        await using var owner = NpgsqlDataSource.Create(settings.Database.OwnerConnection);
        await using var web = new WebDataSource(settings.Database);
        await using var benchmark = new BenchmarkAccess(owner, web);
        var now = settings.Until ?? TimeProvider.System.GetUtcNow();
        var site = settings.SiteIds.Count > 0 ? settings.SiteIds[0] : await LargestSiteAsync(owner, cancellationToken);
        ReportFilter[] filters = settings.Path is null ? [] : [new(FilterField.Path, FilterOperator.Is, [settings.Path])];
        var scope = new ReportScope(site, new(now.AddDays(-settings.Days), now), settings.Zone, filters);
        var queries = OverviewPage.Queries(scope, now).Where(query => query.Name.Contains(settings.Only ?? "", StringComparison.OrdinalIgnoreCase)).ToArray();
        var load = new OverviewLoad(new(web), await benchmark.OpenAsync(site, cancellationToken), settings.Runs, TimeProvider.System);
        await Console.Out.WriteLineAsync($"Site {site}, {scope.Range.From:u} to {scope.Range.Until:u}, {settings.Zone}, {filters.Length} filters, {settings.Runs} runs\n");
        await Console.Out.WriteLineAsync("| Query | p50 ms | p95 ms | Highest ms |\n|---|---|---|---|");
        foreach (var query in queries)
        {
            await load.MeasureAsync(query.Name, [query], cancellationToken);
        }

        if (settings.Only is null)
        {
            await load.MeasureAsync("Page, first view", [.. queries.Where(static query => query.IsOnFirstView)], cancellationToken);
            await load.MeasureAsync("Page, every list", queries, cancellationToken);
        }

        return 0;
    }

    private async Task MeasureAsync(string name, ReportQuery[] queries, CancellationToken cancellationToken)
    {
        var latencies = new Latencies();
        for (var run = -WarmUpRuns; run < runs; run++)
        {
            var startedAt = clock.GetTimestamp();
            await Task.WhenAll(queries.Select(query => RunAsync(query, cancellationToken)));
            if (run >= 0)
            {
                latencies.Add(clock.GetElapsedTime(startedAt));
            }
        }

        var summary = latencies.Summarise();
        await Console.Out.WriteLineAsync($"| {name} ({queries.Length}) | {summary.P50:F0} | {summary.P95:F0} | {summary.Highest:F0} |");
    }

    private async Task RunAsync(ReportQuery query, CancellationToken cancellationToken)
    {
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        await query.RunAsync(session, cancellationToken);
    }

    private static async Task<Guid> LargestSiteAsync(NpgsqlDataSource owner, CancellationToken cancellationToken)
    {
        await using var command = owner.CreateCommand("select site_id from visits group by site_id order by count(*) desc limit 1");
        command.CommandTimeout = 0;
        return (Guid)(await command.ExecuteScalarAsync(cancellationToken))!;
    }
}
