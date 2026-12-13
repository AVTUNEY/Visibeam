using System.Text.Json;
using Npgsql;
using Visibeam.Analytics.Querying;
using Visibeam.Domain.Monitoring;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Errors;

public static class OccurrenceQuery
{
    public static async Task<OccurrenceLookup> RunAsync(
        TenantSession session, ReportScope scope, ErrorFilter filter, Guid? occurrenceId, CancellationToken cancellationToken)
    {
        session.RefuseShares();
        var sql = ReportSql.For(scope);
        await using var command = sql.Command(
            session,
            $"""
            select events.id, events.occurred_at, events.session_id, events.name, events.message, events.stack, events.frames, events.tags,
                events.is_handled, events.release, events.environment, events.path, events.hostname, events.browser, events.operating_system,
                events.device, events.screen, events.country, events.city, events.visit_id
            from {ErrorSql.Source}
            where {ErrorSql.Matching(sql, filter)}{(occurrenceId is { } id ? $" and events.id = {sql.Add(id)}" : "")}
            order by events.occurred_at desc, events.id
            limit 1
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return new(await reader.ReadAsync(cancellationToken) ? Read(reader) : null);
    }

    private static Occurrence Read(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetGuid(0),
        At = reader.GetFieldValue<DateTimeOffset>(1),
        SessionId = reader.GetGuid(2),
        Name = reader.GetString(3),
        Message = reader.GetString(4),
        Stack = Text(reader, 5),
        Frames = Json<ErrorFrame>(reader, 6),
        Tags = Json<ErrorTag>(reader, 7),
        IsHandled = reader.GetBoolean(8),
        Release = Text(reader, 9),
        Environment = Text(reader, 10),
        Path = reader.GetString(11),
        Hostname = Text(reader, 12),
        Browser = Text(reader, 13),
        OperatingSystem = Text(reader, 14),
        Device = Text(reader, 15),
        Screen = Text(reader, 16),
        Country = Text(reader, 17),
        City = Text(reader, 18),
        VisitId = reader.GetGuid(19),
    };

    private static IReadOnlyList<T> Json<T>(NpgsqlDataReader reader, int column) =>
        JsonSerializer.Deserialize<IReadOnlyList<T>>(reader.GetString(column), JsonSerializerOptions.Web) ?? [];

    private static string? Text(NpgsqlDataReader reader, int column) => reader.IsDBNull(column) ? null : reader.GetString(column);
}
