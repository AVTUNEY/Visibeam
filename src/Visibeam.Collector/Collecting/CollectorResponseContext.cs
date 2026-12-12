using System.Text.Json.Serialization;

namespace Visibeam.Collector.Collecting;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(CollectResponse))]
[JsonSerializable(typeof(BatchResponse))]
internal sealed partial class CollectorResponseContext : JsonSerializerContext;
