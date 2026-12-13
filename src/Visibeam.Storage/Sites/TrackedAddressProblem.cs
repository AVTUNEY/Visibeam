namespace Visibeam.Storage.Sites;

public enum TrackedAddressProblem
{
    None,
    NotAllowed,
    NotFound,
    NameRequired,
    InvalidDestination,
    InvalidSlug,
    SlugTaken,
    PaymentOverdue,
}
