using Visibeam.Domain.Plans;

namespace Visibeam.Storage.Configuration;

public sealed class StoredPlan
{
    public required string Code { get; init; }

    public int Position { get; init; }

    public bool IsOffered { get; init; }

    public bool IsStandard { get; init; }

    public long? MonthlyEvents { get; init; }

    public long GraceEvents { get; init; }

    public int? Sites { get; init; }

    public int? Members { get; init; }

    public int? KeptDays { get; init; }

    public string[] Features { get; init; } = [];

    public PastDueRule PastDueRule { get; init; }

    public int PastDueDays { get; init; }

    public Plan ToPlan() => new(Code)
    {
        MonthlyEvents = MonthlyEvents,
        GraceEvents = GraceEvents,
        Sites = Sites,
        Members = Members,
        KeptDays = KeptDays,
        Features = Enum.GetValues<PlanFeature>().Where(feature => Features.Contains($"{feature}")).ToHashSet(),
        PastDueRule = PastDueRule,
        PastDueDays = PastDueDays,
    };
}
