using System.Text.Json.Serialization;

namespace Visibeam.Client;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(ServerEvent))]
[JsonSerializable(typeof(ServerEvent[]))]
[JsonSerializable(typeof(CollectResult))]
[JsonSerializable(typeof(BatchResult))]
internal sealed partial class CollectorJsonContext : JsonSerializerContext;
