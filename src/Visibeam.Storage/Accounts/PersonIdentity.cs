namespace Visibeam.Storage.Accounts;

public sealed record PersonIdentity(Guid Id, string Email, string DisplayName, string Theme, string? Culture, string? TimeZone);
