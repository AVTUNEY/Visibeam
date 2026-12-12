using Visibeam.Analytics.Properties;

namespace Visibeam.Conformance.Scenarios;

public sealed record EventRequest(string? Event, IReadOnlyList<PropertyKey> Properties);
