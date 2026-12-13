using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Visibeam.Client;

public sealed record ServerEvent
{
    public string Kind { get; init; } = EventKinds.Event;

    public Guid Id { get; init; } = Guid.CreateVersion7();

    public string? Name { get; init; }

    public string? Url { get; init; }

    public string? Host { get; init; }

    public string? Referrer { get; init; }

    public string? Title { get; init; }

    public string? Language { get; init; }

    public string? Tag { get; init; }

    public string? Visitor { get; init; }

    public JsonObject? Properties { get; init; }

    [JsonIgnore]
    public DateTimeOffset? OccurredAt { get; init; }

    public string? Ip { get; init; }

    public string? UserAgent { get; init; }

    public long? At => OccurredAt?.ToUnixTimeSeconds();

    public Guid Site { get; internal init; }
}
