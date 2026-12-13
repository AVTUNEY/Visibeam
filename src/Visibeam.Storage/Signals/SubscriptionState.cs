namespace Visibeam.Storage.Signals;

public sealed record SubscriptionState(SubscriptionKind Kind, string SiteName, bool IsActive);
