using System.Text.Json.Serialization;

namespace Visibeam.Ingestion.Recording;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(ContentHeader))]
[JsonSerializable(typeof(InteractionBatch))]
internal sealed partial class RecordingJsonContext : JsonSerializerContext;
