namespace Visibeam.Storage.Workspaces;

public enum WorkspaceProblem
{
    None,
    NotAllowed,
    NotFound,
    NameRequired,
    NameDoesNotMatch,
    LastOwner,
    InvitationNotValid,
    AlreadyMember,
    PlanLimitReached,
    PaymentOverdue,
}
