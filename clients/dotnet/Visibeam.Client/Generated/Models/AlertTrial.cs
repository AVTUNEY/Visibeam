namespace Visibeam.Client;

public sealed record AlertTrial
{
    public required int PeriodsChecked { get; init; }

    public required bool HasEnoughHistory { get; init; }

    public required IReadOnlyList<AlertTrialPeriod> Fired { get; init; }
}
