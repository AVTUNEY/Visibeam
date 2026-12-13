namespace Visibeam.Storage.Accounts;

public sealed record RecoveryLink(string Token, string Email, string Name, string? Culture);
