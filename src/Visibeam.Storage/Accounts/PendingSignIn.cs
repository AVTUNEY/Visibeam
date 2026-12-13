namespace Visibeam.Storage.Accounts;

public sealed record PendingSignIn(bool NeedsSetup, bool IsLocked);
