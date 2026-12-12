namespace Visibeam.Storage.Accounts;

public enum SetupProblem
{
    None,
    AlreadyCompleted,
    WrongCode,
    InvalidEmail,
    NameRequired,
    WorkspaceRequired,
    PasswordTooShort,
}
