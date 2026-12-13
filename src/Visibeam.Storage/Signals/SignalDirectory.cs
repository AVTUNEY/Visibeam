using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Signals;

public sealed class SignalDirectory(WebDataSource database, TenantSessions sessions)
{
    private static readonly TimeSpan _longestNotice = TimeSpan.FromDays(1);

    public Task<IReadOnlyList<DueSignal>> RulesToCheckAsync(DateTimeOffset now, CancellationToken cancellationToken) =>
        FindAsync("select workspace_id, id from rules_to_check($1)", now, cancellationToken);

    public Task<IReadOnlyList<DueSignal>> RulesToNotifyAsync(DateTimeOffset now, CancellationToken cancellationToken) =>
        FindAsync("select workspace_id, id from rules_to_notify($1)", now - _longestNotice, cancellationToken);

    public Task<IReadOnlyList<DueSignal>> ReportsToSendAsync(DateTimeOffset now, CancellationToken cancellationToken) =>
        FindAsync("select workspace_id, id from reports_to_send($1)", now, cancellationToken);

    private async Task<IReadOnlyList<DueSignal>> FindAsync(string sql, DateTimeOffset moment, CancellationToken cancellationToken)
    {
        var found = new List<(Guid Workspace, Guid Id)>();
        await using (var command = database.Source.CreateCommand(sql))
        {
            command.Parameters.Add(new() { Value = moment.UtcDateTime });
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                found.Add((reader.GetGuid(0), reader.GetGuid(1)));
            }
        }

        var due = new List<DueSignal>();
        foreach (var workspace in found.GroupBy(static item => item.Workspace))
        {
            var access = await OpenAsync(sessions, workspace.Key, cancellationToken);
            due.AddRange(access is null ? [] : workspace.Select(item => new DueSignal(access, item.Id)));
        }

        return due;
    }

    internal static async Task<WorkspaceAccess?> OpenAsync(TenantSessions sessions, Guid workspaceId, CancellationToken cancellationToken)
    {
        await using var session = await sessions.OpenAsync(new(workspaceId, "", "", WorkspaceRole.Owner), cancellationToken);
        var workspace = await session.Configuration.Workspaces.FindAsync([workspaceId], cancellationToken);
        return workspace is null ? null : new(workspace.Id, workspace.Name, workspace.Slug, WorkspaceRole.Owner);
    }
}
