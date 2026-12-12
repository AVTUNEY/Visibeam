namespace Visibeam.Storage.Accounts;

public sealed record SetupRequest(string Code, string Email, string DisplayName, string Password, string WorkspaceName);
