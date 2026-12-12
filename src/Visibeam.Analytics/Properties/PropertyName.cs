using Visibeam.Domain.Events;

namespace Visibeam.Analytics.Properties;

public sealed record PropertyName(string Key, PropertyKind Kind, long Count);
