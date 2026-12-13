using System.Text.Json;

namespace Visibeam.Ingestion.Payloads;

public sealed record EventPayload
{
    public Guid Site { get; init; }

    public string? Kind { get; init; }

    public Guid? Id { get; init; }

    public string? Url { get; init; }

    public string? Host { get; init; }

    public string? Referrer { get; init; }

    public string? Title { get; init; }

    public string? Screen { get; init; }

    public string? Language { get; init; }

    public string? Name { get; init; }

    public string? Tag { get; init; }

    public string? Visitor { get; init; }

    public string? Salt { get; init; }

    public JsonElement? Properties { get; init; }

    public VitalsPayload? Vitals { get; init; }

    public ErrorPayload? Error { get; init; }

    public long? At { get; init; }

    public string? Ip { get; init; }

    public string? UserAgent { get; init; }

    public string? Browser { get; init; }

    public string? OperatingSystem { get; init; }

    public string? Device { get; init; }

    public bool HasServerSideFields => At is not null || Ip is not null || UserAgent is not null
        || Browser is not null || OperatingSystem is not null || Device is not null;
}
