namespace Visibeam.Domain.Reporting;

public static class Buckets
{
    private const int MostHourlyDays = 3;
    private const int MostDailyDays = 190;
    private const int MostMonthlyDays = 1100;

    public static BucketUnit DefaultFor(DateRange range) => range.Length.TotalDays switch
    {
        <= 1.0 / 24 => BucketUnit.Minute,
        <= MostHourlyDays => BucketUnit.Hour,
        <= MostDailyDays => BucketUnit.Day,
        <= MostMonthlyDays => BucketUnit.Month,
        _ => BucketUnit.Year,
    };
}
