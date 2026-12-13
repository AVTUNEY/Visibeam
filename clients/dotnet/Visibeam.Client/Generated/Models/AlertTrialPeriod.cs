namespace Visibeam.Client;

public sealed record AlertTrialPeriod
{
    public required Period Period { get; init; }

    public required double? Value { get; init; }

    public required NormalRange? Normal { get; init; }
}
