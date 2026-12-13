using Microsoft.Extensions.Localization;
using Visibeam.Storage.Configuration;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Schedules;

public sealed class ScheduleWords(IStringLocalizer<Text> text)
{
    public string Title(ReportSchedule schedule) => text[$"Schedule{schedule.Rhythm}"];

    public string Detail(ReportSchedule schedule)
    {
        var format = ReportFormats.In(TimeZoneInfo.FindSystemTimeZoneById(schedule.TimeZone), text);
        var rhythm = text[$"ScheduleDetail{schedule.Rhythm}", format.Hour(schedule.Hour), schedule.TimeZone].Value;
        var next = schedule.IsPaused ? "" : $" {text["ScheduleNext", format.Timestamp(schedule.DueAt)]}";
        return $"{rhythm}{next} {text["ScheduleRecipients", format.Number(schedule.Recipients.Length)]}";
    }
}
