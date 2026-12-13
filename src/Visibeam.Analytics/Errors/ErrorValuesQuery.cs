using Visibeam.Analytics.Querying;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Errors;

public static class ErrorValuesQuery
{
    public static async Task<IReadOnlyList<ErrorValue>> RunAsync(
        TenantSession session, ReportScope scope, ErrorFilter filter, ErrorField field, int limit, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        var column = Column(field);
        await using var command = sql.Command(
            session,
            $"""
            select {column}, count(*)
            from {ErrorSql.Source}
            where {ErrorSql.Matching(sql, filter)} and {column} <> ''
            group by 1
            order by 2 desc, 1
            limit {sql.Add(limit)}
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var values = new List<ErrorValue>();
        while (await reader.ReadAsync(cancellationToken))
        {
            values.Add(new(reader.GetString(0), reader.GetInt64(1)));
        }

        return values;
    }

    private static string Column(ErrorField field) => field switch
    {
        ErrorField.Release => "events.release",
        ErrorField.Environment => "events.environment",
        ErrorField.Browser => "events.browser",
        ErrorField.Page => "events.path",
        _ => throw new ArgumentOutOfRangeException(nameof(field), field, "The field has no column."),
    };
}
