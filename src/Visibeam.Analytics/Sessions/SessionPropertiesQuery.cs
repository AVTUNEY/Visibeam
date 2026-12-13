using Visibeam.Domain.Events;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Sessions;

public static class SessionPropertiesQuery
{
    private static readonly string _text =
        $"""
        select {PropertyRows.Columns("property")}
        from session_properties as property
        where property.site_id = $1 and property.session_id = $2
        order by property.key
        """;

    public static async Task<IReadOnlyList<EventProperty>> RunAsync(
        TenantSession session, Guid siteId, Guid sessionId, CancellationToken cancellationToken)
    {
        session.RefuseShares();
        await using var command = session.Command(_text);
        command.Parameters.Add(new() { Value = siteId });
        command.Parameters.Add(new() { Value = sessionId });
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var properties = new List<EventProperty>();
        while (await reader.ReadAsync(cancellationToken))
        {
            properties.Add(PropertyRows.Read(reader, 0));
        }

        return properties;
    }
}
