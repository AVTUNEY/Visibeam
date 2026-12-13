using Microsoft.EntityFrameworkCore;
using Visibeam.Storage.Configuration;

namespace Visibeam.Storage.Auditing;

internal static class AuditQuery
{
    private const string Escape = "\\";

    public static async Task<IReadOnlyList<AuditRow>> RunAsync(
        ConfigurationContext context, Guid? workspaceId, string? workspace, AuditFilter filter, int most, CancellationToken cancellationToken)
    {
        var entries = await Matching(context.AuditEntries.AsNoTracking().Where(entry => entry.WorkspaceId == workspaceId), filter)
            .OrderByDescending(static entry => entry.OccurredAt).ThenByDescending(static entry => entry.Id)
            .Take(most)
            .ToListAsync(cancellationToken);
        return
        [
            .. entries.Select(entry =>
                new AuditRow(entry.Id, entry.OccurredAt, entry.PersonName, new(entry.Action, entry.Subject, entry.Earlier, entry.Later), workspace)),
        ];
    }

    private static string Plain(string text) => text
        .Replace(Escape, Escape + Escape, StringComparison.Ordinal)
        .Replace("%", $"{Escape}%", StringComparison.Ordinal)
        .Replace("_", $"{Escape}_", StringComparison.Ordinal);

    private static IQueryable<AuditEntry> Matching(IQueryable<AuditEntry> entries, AuditFilter filter)
    {
        if (filter.Action is { } action)
        {
            entries = entries.Where(entry => entry.Action == action);
        }

        if (!string.IsNullOrWhiteSpace(filter.Person))
        {
            var pattern = $"%{Plain(filter.Person.Trim())}%";
            entries = entries.Where(entry => entry.PersonName != null && EF.Functions.ILike(entry.PersonName, pattern, Escape));
        }

        if (filter.From is { } from)
        {
            entries = entries.Where(entry => entry.OccurredAt >= from);
        }

        if (filter.Until is { } until)
        {
            entries = entries.Where(entry => entry.OccurredAt < until);
        }

        return filter.After is { } after
            ? entries.Where(entry => entry.OccurredAt < after.OccurredAt || (entry.OccurredAt == after.OccurredAt && entry.Id.CompareTo(after.Id) < 0))
            : entries;
    }
}
