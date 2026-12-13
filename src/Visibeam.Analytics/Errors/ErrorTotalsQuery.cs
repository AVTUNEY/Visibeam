using Visibeam.Analytics.Querying;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Errors;

public static class ErrorTotalsQuery
{
    public static async Task<ErrorTotals> RunAsync(
        TenantSession session, ReportScope scope, ErrorFilter filter, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        await using var command = sql.Command(
            session,
            $"""
            select count(*), count(distinct events.visit_id), count(distinct events.issue_id)
            from {ErrorSql.Source}
            where {ErrorSql.Matching(sql, filter)}
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);
        return new(reader.GetInt64(0), reader.GetInt64(1), reader.GetInt64(2));
    }
}
