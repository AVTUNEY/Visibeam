using Visibeam.Domain.Accounts;

namespace Visibeam.Storage.Administration;

public sealed record InstallationSettings(bool PasswordSignIn, WorkspaceCreation WorkspaceCreation, bool RequiresSecondFactor);
