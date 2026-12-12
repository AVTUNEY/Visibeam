using Visibeam.Domain.Reporting;
using Visibeam.Storage.Configuration;

namespace Visibeam.Storage.Annotations;

public static class AnnotationMoment
{
    public static DateTimeOffset Of(Annotation note, TimeZoneInfo zone) =>
        note.IsAllDay ? RangeSelection.StartOfDay(Day(note, zone), zone) : note.OccurredAt;

    public static DateOnly Day(Annotation note, TimeZoneInfo zone) =>
        note.IsAllDay ? DateOnly.FromDateTime(note.OccurredAt.UtcDateTime) : DayIn(note.OccurredAt, zone);

    internal static DateOnly DayIn(DateTimeOffset moment, TimeZoneInfo zone) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(moment, zone).DateTime);

    internal static DateTimeOffset OfDay(DateOnly day) => new(day.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);

    internal static DateTimeOffset At(DateOnly day, TimeOnly time, TimeZoneInfo zone)
    {
        var local = day.ToDateTime(time);
        while (zone.IsInvalidTime(local))
        {
            local = local.AddMinutes(1);
        }

        return new DateTimeOffset(local, zone.GetUtcOffset(local)).ToUniversalTime();
    }
}
