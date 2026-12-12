using Npgsql;
using Visibeam.Domain.Events;

namespace Visibeam.Analytics.Sessions;

internal static class PropertyRows
{
    public static string Columns(string table) => $"{table}.key, {table}.kind, {table}.text_value, {table}.number_value, {table}.date_value";

    public static EventProperty Read(NpgsqlDataReader reader, int first) => new(
        reader.GetString(first),
        (PropertyKind)reader.GetInt16(first + 1),
        reader.IsDBNull(first + 2) ? null : reader.GetString(first + 2),
        reader.IsDBNull(first + 3) ? null : reader.GetDecimal(first + 3),
        reader.IsDBNull(first + 4) ? null : reader.GetFieldValue<DateTimeOffset>(first + 4));
}
