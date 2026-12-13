namespace Visibeam.Web.Api.Contracts;

internal sealed record AlertTrial(int PeriodsChecked, bool HasEnoughHistory, IReadOnlyList<AlertTrialPeriod> Fired);
