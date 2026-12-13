namespace Visibeam.Storage.Administration;

public sealed record OperationsOverview(
    DateTimeOffset At, IReadOnlyList<CollectorState> Collectors, long DatabaseBytes, long EventBytes, DateOnly? OldestMonth, DateOnly NextMonth, bool IsNextMonthReady)
{
    public long StoredLastMinute => Collectors.Where(collector => !collector.IsSilent(At)).Sum(static collector => collector.StoredLastMinute);
}
