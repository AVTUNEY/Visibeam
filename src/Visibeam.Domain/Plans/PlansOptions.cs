namespace Visibeam.Domain.Plans;

public sealed class PlansOptions
{
    public const string Section = "Plans";

    public string Standard { get; set; } = Plan.Unlimited;

    public Dictionary<string, PlanOptions> Offered { get; set; } = [];
}
