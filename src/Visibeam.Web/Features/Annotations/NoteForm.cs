using System.Globalization;
using Visibeam.Storage.Annotations;
using Visibeam.Storage.Configuration;

namespace Visibeam.Web.Features.Annotations;

public sealed class NoteForm
{
    private const string DateFormat = "yyyy-MM-dd";
    private const string TimeFormat = "HH:mm";

    public Guid? Id { get; init; }

    public string Day { get; set; } = "";

    public bool IsAllDay { get; set; } = true;

    public string Time { get; set; } = "12:00";

    public string Note { get; set; } = "";

    public static NoteForm On(DateOnly day) => new() { Day = Text(day) };

    public static NoteForm From(Annotation note, TimeZoneInfo zone) => new()
    {
        Id = note.Id,
        Day = Text(AnnotationMoment.Day(note, zone)),
        IsAllDay = note.IsAllDay,
        Time = note.IsAllDay ? "12:00" : TimeZoneInfo.ConvertTime(note.OccurredAt, zone).ToString(TimeFormat, CultureInfo.InvariantCulture),
        Note = note.Note,
    };

    public AnnotationDraft? ToDraft()
    {
        if (!DateOnly.TryParseExact(Day, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
        {
            return null;
        }

        if (IsAllDay)
        {
            return new(day, null, Note);
        }

        return TimeOnly.TryParse(Time, CultureInfo.InvariantCulture, out var time) ? new(day, time, Note) : null;
    }

    private static string Text(DateOnly day) => day.ToString(DateFormat, CultureInfo.InvariantCulture);
}
