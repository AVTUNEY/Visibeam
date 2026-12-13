using Visibeam.Domain.Signals;
using Visibeam.Storage.Configuration;

namespace Visibeam.Web.Api.Contracts;

internal sealed record ScheduleDetails(
    Guid Id,
    ReportRhythm Rhythm,
    int Hour,
    string Zone,
    IReadOnlyList<Guid> Recipients,
    bool IsPaused,
    DateTimeOffset NextAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    public static ScheduleDetails Of(ReportSchedule schedule) => new(
        schedule.Id, schedule.Rhythm, schedule.Hour, schedule.TimeZone, schedule.Recipients, schedule.IsPaused, schedule.DueAt, schedule.CreatedAt, schedule.UpdatedAt);
}
