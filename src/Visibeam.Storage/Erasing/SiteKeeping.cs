namespace Visibeam.Storage.Erasing;

public sealed record SiteKeeping(int? OwnDays, int? PlanDays)
{
    public int? Days => Math.Min(OwnDays ?? int.MaxValue, PlanDays ?? int.MaxValue) is var days && days == int.MaxValue ? null : days;
}
