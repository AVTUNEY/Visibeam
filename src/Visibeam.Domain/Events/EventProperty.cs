namespace Visibeam.Domain.Events;

public sealed record EventProperty(string Key, PropertyKind Kind, string? Text, decimal? Number = null, DateTimeOffset? Date = null);
