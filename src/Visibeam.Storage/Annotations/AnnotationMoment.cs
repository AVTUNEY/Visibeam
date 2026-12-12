using Visibeam.Domain.Reporting;
using Visibeam.Storage.Configuration;

namespace Visibeam.Storage.Annotations;

public static class AnnotationMoment
{
    public static DateTimeOffset Of(Annotation note, TimeZoneInfo zone) =>
        note.IsAllDay ? LocalTime.StartOfDay(Day(note, zone), zone) : note.OccurredAt;

    public static DateOnly Day(Annotation note, TimeZoneInfo zone) =>
        note.IsAllDay ? DateOnly.FromDateTime(note.OccurredAt.UtcDateTime) : DayIn(note.OccurredAt, zone);

    internal static DateOnly DayIn(DateTimeOffset moment, TimeZoneInfo zone) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(moment, zone).DateTime);

    internal static DateTimeOffset OfDay(DateOnly day) => new(day.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
}
