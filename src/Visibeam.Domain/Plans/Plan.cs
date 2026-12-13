namespace Visibeam.Domain.Plans;

public sealed record Plan(string Code)
{
    public const string Unlimited = "unlimited";

    public long? MonthlyEvents { get; init; }

    public long GraceEvents { get; init; }

    public int? Sites { get; init; }

    public int? Members { get; init; }

    public int? KeptDays { get; init; }

    public IReadOnlySet<PlanFeature> Features { get; init; } = new HashSet<PlanFeature>();

    public PastDueRule PastDueRule { get; init; }

    public int PastDueDays { get; init; }

    public bool AllowsSites(int existing) => Sites is not { } limit || existing < limit;

    public bool AllowsMembers(int existing) => Members is not { } limit || existing < limit;
}
