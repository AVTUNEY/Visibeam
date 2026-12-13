using System.Text.Json.Serialization;
using Visibeam.Domain.Monitoring;

namespace Visibeam.Storage.Events;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(IReadOnlyList<ErrorFrame>))]
[JsonSerializable(typeof(IReadOnlyList<ErrorTag>))]
internal sealed partial class ErrorJsonContext : JsonSerializerContext;
