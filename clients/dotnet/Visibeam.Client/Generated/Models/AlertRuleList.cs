namespace Visibeam.Client;

public sealed record AlertRuleList
{
    public required IReadOnlyList<AlertRuleDetails> Items { get; init; }
}
