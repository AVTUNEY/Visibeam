using System.Text.Json.Serialization;
using Visibeam.Ingestion.Events;

namespace Visibeam.Ingestion.Payloads;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(EventPayload))]
[JsonSerializable(typeof(EventPayload[]))]
[JsonSerializable(typeof(CollectedEvent))]
public sealed partial class CollectorJsonContext : JsonSerializerContext;
