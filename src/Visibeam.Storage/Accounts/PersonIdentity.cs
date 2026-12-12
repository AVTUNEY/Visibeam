namespace Visibeam.Storage.Accounts;

public sealed record PersonIdentity(Guid Id, Guid SessionId, string Email, string DisplayName, string Theme, string? Culture, string? TimeZone);
