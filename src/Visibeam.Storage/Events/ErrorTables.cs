using System.Text.Json;
using Visibeam.Domain.Monitoring;

namespace Visibeam.Storage.Events;

internal static class ErrorTables
{
    private const string Columns =
        $"{PlacedColumns.Identity}, issue_id, name, message, stack, frames, tags, is_handled, release, environment, {PlacedColumns.Context}";

    private const string UpsertIssues =
        """
        insert into error_issues (id, workspace_id, site_id, name, message, first_seen_at, last_seen_at)
        select * from unnest($1::uuid[], $2::uuid[], $3::uuid[], $4::text[], $5::text[], $6::timestamptz[], $7::timestamptz[])
            as batch (id, workspace_id, site_id, name, message, first_seen_at, last_seen_at)
        order by site_id, id
        on conflict (site_id, id) do update set
            first_seen_at = least(error_issues.first_seen_at, excluded.first_seen_at),
            last_seen_at = greatest(error_issues.last_seen_at, excluded.last_seen_at),
            status = case when error_issues.status = $8 and excluded.last_seen_at > error_issues.status_changed_at then $9 else error_issues.status end,
            reopened_at = case when error_issues.status = $8 and excluded.last_seen_at > error_issues.status_changed_at
                then excluded.last_seen_at else error_issues.reopened_at end
        """;

    private static readonly StagedTable<PlacedEvent> _occurrences = new("error_occurrences", Columns, WriteRowAsync);

    public static async Task WriteAsync(WriteScope scope, IReadOnlyList<PlacedEvent> events)
    {
        var errors = events.Where(static placed => placed.Event.Error is not null).ToArray();
        if (errors.Length == 0)
        {
            return;
        }

        await WriteIssuesAsync(scope, errors);
        await _occurrences.WriteAsync(scope, errors);
    }

    private static Task WriteIssuesAsync(WriteScope scope, PlacedEvent[] errors)
    {
        var issues = errors.GroupBy(static placed => (placed.Event.SiteId, placed.Event.Error!.IssueId))
            .Select(static group => (First: group.First().Event, Last: group.Last().Event))
            .ToArray();
        return scope.ExecuteAsync(
            UpsertIssues,
            issues.Select(static issue => issue.First.Error!.IssueId).ToArray(),
            issues.Select(static issue => issue.First.WorkspaceId).ToArray(),
            issues.Select(static issue => issue.First.SiteId).ToArray(),
            issues.Select(static issue => issue.First.Error!.Name).ToArray(),
            issues.Select(static issue => issue.First.Error!.Message).ToArray(),
            issues.Select(static issue => issue.First.OccurredAt.UtcDateTime).ToArray(),
            issues.Select(static issue => issue.Last.OccurredAt.UtcDateTime).ToArray(),
            (short)IssueStatus.Resolved,
            (short)IssueStatus.Unresolved);
    }

    private static async Task WriteRowAsync(RowWriter row, PlacedEvent placed)
    {
        var error = placed.Event.Error!;
        await PlacedColumns.WriteIdentityAsync(row, placed);
        await row.WriteAsync(error.IssueId);
        await row.WriteAsync(error.Name);
        await row.WriteAsync(error.Message);
        await row.WriteAsync(error.Stack);
        await row.WriteJsonAsync(JsonSerializer.Serialize(error.Frames, ErrorJsonContext.Default.IReadOnlyListErrorFrame));
        await row.WriteJsonAsync(JsonSerializer.Serialize(error.Tags, ErrorJsonContext.Default.IReadOnlyListErrorTag));
        await row.WriteAsync(error.IsHandled);
        await row.WriteAsync(error.Release);
        await row.WriteAsync(error.Environment);
        await PlacedColumns.WriteContextAsync(row, placed);
    }
}
