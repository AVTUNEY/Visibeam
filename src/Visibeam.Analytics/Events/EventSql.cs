using Visibeam.Analytics.Querying;

namespace Visibeam.Analytics.Events;

internal static class EventSql
{
    public static string Custom(string? name, ReportSql sql) =>
        $"events.kind = {ReportSql.CustomEvent}{(name is null ? "" : $" and events.name = {sql.Add(name)}")}";
}
