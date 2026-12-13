using System.Text.Json;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Visitors;

internal sealed class VisitorFile(TenantSession session, Guid siteId, Guid[] sessions, Stream output, CancellationToken cancellationToken)
{
    public async Task WriteAsync(string site, string visitor, DateTimeOffset now, IReadOnlyList<VisitorTable> tables)
    {
        await using var json = new Utf8JsonWriter(output, new JsonWriterOptions { Indented = true });
        json.WriteStartObject();
        json.WriteString("site", site);
        json.WriteString("visitor", visitor);
        json.WriteString("exported_at", now);
        await WriteRowsAsync(json, "sessions", "site_id = $1 and id = any($2)");
        foreach (var table in tables)
        {
            await WriteRowsAsync(json, table.Name, table.Owned);
        }

        json.WriteEndObject();
        await json.FlushAsync(cancellationToken);
    }

    private async Task WriteRowsAsync(Utf8JsonWriter json, string table, string owned)
    {
        json.WriteStartArray(table);
        await using var command = session.Command($"select (to_jsonb({table}) - 'workspace_id' - 'site_id')::text from {table} where {owned}");
        command.Parameters.Add(new() { Value = siteId });
        command.Parameters.Add(new() { Value = sessions });
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            json.WriteRawValue(reader.GetString(0));
            if (json.BytesPending > ushort.MaxValue)
            {
                await json.FlushAsync(cancellationToken);
            }
        }

        json.WriteEndArray();
    }
}
