namespace Visibeam.Storage.Administration;

public enum AdministrationProblem
{
    None,
    NotAllowed,
    NotFound,
    NameRequired,
    InvalidEmail,
    EmailTaken,
    LastAdministrator,
    OwnAccount,
    OwnsWorkspaces,
    NameDoesNotMatch,
    NotMember,
}
