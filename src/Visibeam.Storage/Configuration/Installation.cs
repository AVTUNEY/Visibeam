using Visibeam.Domain.Accounts;

namespace Visibeam.Storage.Configuration;

public sealed class Installation
{
    public short Id { get; init; }

    public byte[]? SetupCodeHash { get; set; }

    public DateTimeOffset? CompletedAt { get; set; }

    public bool PasswordSignIn { get; set; } = true;

    public WorkspaceCreation WorkspaceCreation { get; set; } = WorkspaceCreation.Everyone;
}
