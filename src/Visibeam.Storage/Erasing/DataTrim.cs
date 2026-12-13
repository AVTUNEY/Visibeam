using Microsoft.Extensions.Logging;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Erasing;

public sealed partial class DataTrim(WebDataSource database, SiteErasure erasure, TimeProvider clock, ILogger<DataTrim> logger)
{
    private const string Pending = "select workspace_id, site_id, kept_from from sites_to_trim($1)";
    private const string DropMonth = "select drop_expired_month($1)";

    private const string MarkStart =
        """
        update sites set data_from = greatest(data_from, $2)
        where id = $1 and (
            created_at < $2 or data_from is not null
            or exists (select from events where events.site_id = $1 and events.occurred_at < $2)
            or exists (select from sessions where sessions.site_id = $1 and sessions.first_seen_at < $2))
        """;

    public Task RunAsync(CancellationToken cancellationToken) => RunAsync(ErasureLimits.Standard, cancellationToken);

    public async Task RunAsync(ErasureLimits limits, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var targets = await PendingAsync(now, cancellationToken);
        foreach (var target in targets)
        {
            await TryAsync(target, () => erasure.InPieceAsync(target, static piece => piece.ExecuteAsync(MarkStart), cancellationToken));
        }

        while (await DropMonthAsync(now, cancellationToken) is { } month)
        {
            MonthDropped(month);
        }

        foreach (var target in targets)
        {
            await TryAsync(target, () => erasure.EraseAsync(target, limits, cancellationToken));
        }
    }

    private async Task TryAsync(ErasureTarget target, Func<Task> step)
    {
        try
        {
            await step();
        }
        catch (Exception exception) when (StorageFaults.IsFault(exception))
        {
            SiteWaits(target.SiteId, exception);
        }
    }

    private async Task<string?> DropMonthAsync(DateTime now, CancellationToken cancellationToken)
    {
        await using var command = database.Source.CreateCommand(DropMonth);
        command.Parameters.Add(new() { Value = now });
        return await command.ExecuteScalarAsync(cancellationToken) as string;
    }

    private async Task<IReadOnlyList<ErasureTarget>> PendingAsync(DateTime now, CancellationToken cancellationToken)
    {
        await using var command = database.Source.CreateCommand(Pending);
        command.Parameters.Add(new() { Value = now });
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var pending = new List<ErasureTarget>();
        while (await reader.ReadAsync(cancellationToken))
        {
            pending.Add(new(new(reader.GetGuid(0), "", "", WorkspaceRole.Owner), reader.GetGuid(1), null, null, reader.GetDateTime(2)));
        }

        return pending;
    }

    [LoggerMessage(2205, LogLevel.Information, "Every event in {Month} was older than its site keeps. The month was dropped.")]
    private partial void MonthDropped(string month);

    [LoggerMessage(2206, LogLevel.Warning, "Old data of site {SiteId} could not be removed now. The next run continues.")]
    private partial void SiteWaits(Guid siteId, Exception exception);
}
