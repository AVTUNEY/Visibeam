using System.Text.Json;

namespace Visibeam.Ingestion.Payloads;

public sealed record ErrorPayload
{
    public string? Name { get; init; }

    public string? Message { get; init; }

    public string? Stack { get; init; }

    public bool? Handled { get; init; }

    public string? Release { get; init; }

    public string? Environment { get; init; }

    public JsonElement? Tags { get; init; }

    public JsonElement? Fingerprint { get; init; }
}
