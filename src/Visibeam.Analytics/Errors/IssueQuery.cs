using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Errors;

public static class IssueQuery
{
    public static async Task<IssueLookup> RunAsync(TenantSession session, Guid siteId, Guid issueId, CancellationToken cancellationToken)
    {
        session.RefuseShares();
        await using var command = session.Command(
            $"select {IssueSql.Columns} from error_issues as issue where issue.site_id = $1 and issue.id = $2");
        command.Parameters.Add(new() { Value = siteId });
        command.Parameters.Add(new() { Value = issueId });
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return new(await reader.ReadAsync(cancellationToken) ? IssueSql.Read(reader) : null);
    }
}
