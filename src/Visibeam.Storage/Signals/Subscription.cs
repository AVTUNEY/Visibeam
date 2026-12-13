namespace Visibeam.Storage.Signals;

public sealed record Subscription(SubscriptionKind Kind, Guid WorkspaceId, Guid ItemId, Guid PersonId);
