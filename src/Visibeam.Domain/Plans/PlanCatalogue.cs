namespace Visibeam.Domain.Plans;

public sealed class PlanCatalogue
{
    public const int ShortestKeptDays = 30;

    private readonly Dictionary<string, PlanOptions> _options;

    public PlanCatalogue(PlansOptions options)
    {
        _options = options.Offered;
        Offered = options.Offered.Count == 0
            ? [new(Plan.Unlimited) { Features = Enum.GetValues<PlanFeature>().ToHashSet() }]
            : [.. options.Offered.Select(static entry => Build(entry.Key, entry.Value)).OrderBy(static plan => plan.MonthlyEvents ?? long.MaxValue)];
        Standard = Offered.FirstOrDefault(plan => plan.Code == options.Standard)
            ?? throw new InvalidOperationException($"{PlansOptions.Section}:{nameof(PlansOptions.Standard)} names the plan {options.Standard}, which is not offered.");
    }

    public IReadOnlyList<Plan> Offered { get; }

    public Plan Standard { get; }

    public bool HasChoice => Offered.Count > 1;

    public Plan? Find(string? code) => Offered.FirstOrDefault(plan => plan.Code == code);

    public string? Name(string code, string language) =>
        _options.TryGetValue(code, out var plan) ? plan.Names.GetValueOrDefault(language) ?? plan.Names.Values.FirstOrDefault() : null;

    public string Price(string code) => _options.TryGetValue(code, out var plan) ? plan.Price : "";

    private static Plan Build(string code, PlanOptions options)
    {
        if (options.MonthlyEvents <= 0 || options.Sites <= 0 || options.Members <= 0 || options.KeptDays < ShortestKeptDays
            || options.GraceEvents < 0 || options.PastDueDays < 0 || !Enum.IsDefined(options.WhenPastDue))
        {
            throw new InvalidOperationException($"The limits of the plan {code} are not valid.");
        }

        return new(code)
        {
            MonthlyEvents = options.MonthlyEvents,
            GraceEvents = options.GraceEvents,
            Sites = options.Sites,
            Members = options.Members,
            KeptDays = options.KeptDays,
            Features = options.Features.ToHashSet(),
            PastDueRule = options.WhenPastDue,
            PastDueDays = options.PastDueDays,
        };
    }
}
