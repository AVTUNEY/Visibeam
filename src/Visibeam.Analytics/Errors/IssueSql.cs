using Npgsql;
using Visibeam.Domain.Monitoring;

namespace Visibeam.Analytics.Errors;

internal static class IssueSql
{
    public const string Columns = "issue.id, issue.name, issue.message, issue.status, issue.reopened_at, issue.first_seen_at, issue.last_seen_at";
    public const int Width = 7;

    public static Issue Read(NpgsqlDataReader reader) => new(
        reader.GetGuid(0),
        reader.GetString(1),
        reader.GetString(2),
        (IssueStatus)reader.GetInt16(3),
        reader.IsDBNull(4) ? null : reader.GetFieldValue<DateTimeOffset>(4),
        reader.GetFieldValue<DateTimeOffset>(5),
        reader.GetFieldValue<DateTimeOffset>(6));
}
