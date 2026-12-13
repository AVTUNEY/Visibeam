namespace Visibeam.Domain.Plans;

public enum PastDueRule : short
{
    KeepWorking = 0,
    NothingNew = 1,
    NoAccess = 2,
}
