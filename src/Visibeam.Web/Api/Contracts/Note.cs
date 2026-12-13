using Visibeam.Storage.Annotations;
using Visibeam.Storage.Configuration;

namespace Visibeam.Web.Api.Contracts;

internal sealed record Note(Guid Id, string Text, DateOnly Day, DateTimeOffset At, bool IsAllDay, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt)
{
    public static Note Of(Annotation note, TimeZoneInfo zone)
    {
        var at = TimeZoneInfo.ConvertTime(AnnotationMoment.Of(note, zone), zone);
        return new(note.Id, note.Note, AnnotationMoment.Day(note, zone), at, note.IsAllDay, note.CreatedAt, note.UpdatedAt);
    }
}
