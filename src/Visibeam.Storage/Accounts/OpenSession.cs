namespace Visibeam.Storage.Accounts;

public sealed record OpenSession(Guid Id, string? Browser, DateTimeOffset CreatedAt, DateTimeOffset LastSeenAt);
