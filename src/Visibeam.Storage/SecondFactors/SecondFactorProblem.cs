namespace Visibeam.Storage.SecondFactors;

public enum SecondFactorProblem
{
    None,
    WrongCode,
    Locked,
    WrongPassword,
    AlreadyOn,
    NotOn,
    Expired,
}
