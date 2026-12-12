namespace Visibeam.Ingestion.Identity;

internal static class SaltPeriod
{
    private const int DaysPerWeek = 7;

    public static int Number(SaltRotation rotation, DateTimeOffset occurredAt)
    {
        var day = DateOnly.FromDateTime(occurredAt.UtcDateTime);
        return rotation switch
        {
            SaltRotation.Daily => day.DayNumber,
            SaltRotation.Weekly => (day.DayNumber + 1) / DaysPerWeek,
            SaltRotation.Monthly => (day.Year * 12) + day.Month,
            _ => 0,
        };
    }
}
