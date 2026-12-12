using Visibeam.Components.Charts;
using Visibeam.Components.Formatting;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Annotations;
using Visibeam.Storage.Configuration;

namespace Visibeam.Web.Features.Annotations;

public static class NoteMarkers
{
    public static IReadOnlyList<ChartMarker> For(
        IReadOnlyList<Annotation> notes, IReadOnlyList<DateTimeOffset> buckets, TimeZoneInfo zone, ReportFormat format) =>
    [
        .. notes.Select(note => new ChartMarker(BucketOf(AnnotationMoment.Of(note, zone), buckets), Moment(note, zone, format), note.Note))
            .Where(static marker => marker.Index >= 0),
    ];

    public static string Moment(Annotation note, TimeZoneInfo zone, ReportFormat format) =>
        format.Moment(AnnotationMoment.Of(note, zone), note.IsAllDay ? BucketUnit.Day : BucketUnit.Hour);

    private static int BucketOf(DateTimeOffset moment, IReadOnlyList<DateTimeOffset> buckets)
    {
        var index = -1;
        while (index + 1 < buckets.Count && buckets[index + 1] <= moment)
        {
            index++;
        }

        return index;
    }
}
