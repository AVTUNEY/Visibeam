namespace Visibeam.Domain.Plans;

public sealed class PlanOptions
{
    public Dictionary<string, string> Names { get; set; } = [];

    public string Price { get; set; } = "";

    public long? MonthlyEvents { get; set; }

    public long GraceEvents { get; set; }

    public int? Sites { get; set; }

    public int? Members { get; set; }

    public int? KeptDays { get; set; }

    public PlanFeature[] Features { get; set; } = [];

    public PastDueRule WhenPastDue { get; set; } = PastDueRule.NothingNew;

    public int PastDueDays { get; set; } = 14;
}
