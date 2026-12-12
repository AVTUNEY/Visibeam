namespace Visibeam.Domain.Reporting;

public static class LocalTime
{
    public static DateTimeOffset StartOfDay(DateOnly day, TimeZoneInfo zone) => ToMoment(day.ToDateTime(TimeOnly.MinValue), zone);

    public static DateTimeOffset Shift(DateTimeOffset moment, TimeZoneInfo zone, Func<DateTime, DateTime> change)
    {
        var local = TimeZoneInfo.ConvertTime(moment, zone).DateTime;
        return StartOfDay(DateOnly.FromDateTime(local), zone) == moment
            ? StartOfDay(DateOnly.FromDateTime(change(local.Date)), zone)
            : ToMoment(change(local), zone);
    }

    private static DateTimeOffset ToMoment(DateTime local, TimeZoneInfo zone)
    {
        while (zone.IsInvalidTime(local))
        {
            local = local.AddMinutes(15);
        }

        var offset = zone.IsAmbiguousTime(local) ? zone.GetAmbiguousTimeOffsets(local).Max() : zone.GetUtcOffset(local);
        return new DateTimeOffset(local, offset).ToUniversalTime();
    }
}
