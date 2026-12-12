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
        ReportFilter[] filters = settings.FilterPage is null ? [] : [new(FilterField.Path, FilterOperator.Is, [settings.FilterPage])];
        var scope = new ReportScope(site, new(now.AddDays(-settings.Days), now), settings.Zone, FilterSet.Of(filters));
        var queries = OverviewPage.Queries(scope, now);
        var load = new OverviewLoad(new(web), await benchmark.OpenAsync(site, cancellationToken), settings.Runs, TimeProvider.System);
        await Console.Out.WriteLineAsync($"Site {site}, {scope.Range.From:u} to {scope.Range.Until:u}, {settings.Zone}, {filters.Length} filters, {settings.Runs} runs\n");
        await Console.Out.WriteLineAsync("| Query | p50 ms | p95 ms | Highest ms |\n|---|---|---|---|");
        var activity = OverviewPage.Activity(scope, now);
        (string Name, ReportQuery First, ReportQuery[] Others)[] measurements =
        [
            (activity.Name, activity, []),
            .. queries.Select(static query => (query.Name, query, Array.Empty<ReportQuery>())),
            ("Overview as opened", activity, [.. queries.Where(static query => query.IsShownFirst)]),
            ("Overview with every list", activity, [.. queries]),
        ];
        foreach (var (name, first, others) in measurements.Where(item => item.Name.Contains(settings.Only ?? "", StringComparison.OrdinalIgnoreCase)))
        {
            await load.MeasureAsync(name, first, others, cancellationToken);
        }

        return 0;
    }

    private async Task MeasureAsync(string name, ReportQuery first, ReportQuery[] others, CancellationToken cancellationToken)
    {
        var latencies = new Latencies();
        for (var run = -WarmUpRuns; run < runs; run++)
        {
            var startedAt = clock.GetTimestamp();
            await RunAsync(first, cancellationToken);
            await Task.WhenAll(others.Select(query => RunAsync(query, cancellationToken)));
            if (run >= 0)
            {
                latencies.Add(clock.GetElapsedTime(startedAt));
            }
        }

        var summary = latencies.Summarise();
        await Console.Out.WriteLineAsync($"| {name} ({others.Length + 1}) | {summary.P50:F0} | {summary.P95:F0} | {summary.Highest:F0} |");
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
