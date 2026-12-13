namespace Visibeam.Storage.Shares;

public enum ShareProblem
{
    None,
    NotAllowed,
    NotFound,
    NameRequired,
    InvalidSlug,
    SlugTaken,
    PasswordTooShort,
    SectionRequired,
    InvalidFrameOrigin,
    TooMany,
}
