using Npgsql;

namespace Visibeam.Analytics.Sessions;

internal static class VisitorSql
{
    public static string Columns(string table) =>
        $"{table}.country, {table}.region, {table}.city, {table}.device, {table}.browser, {table}.operating_system, sessions.distinct_id";

    public static SessionVisitor Read(NpgsqlDataReader reader, int first) => new()
    {
        Country = Text(reader, first),
        Region = Text(reader, first + 1),
        City = Text(reader, first + 2),
        Device = Text(reader, first + 3),
        Browser = Text(reader, first + 4),
        OperatingSystem = Text(reader, first + 5),
        Identity = Text(reader, first + 6),
    };

    public static string? Text(NpgsqlDataReader reader, int column) =>
        reader.IsDBNull(column) || reader.GetString(column) is not { Length: > 0 } text ? null : text;
}
