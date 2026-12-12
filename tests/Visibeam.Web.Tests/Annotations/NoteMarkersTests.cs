using System.Globalization;
using Visibeam.Components.Formatting;
using Visibeam.Storage.Configuration;
using Visibeam.Web.Features.Annotations;

namespace Visibeam.Web.Tests.Annotations;

public sealed class NoteMarkersTests
{
    private static readonly TimeZoneInfo _tbilisi = TimeZoneInfo.FindSystemTimeZoneById("Asia/Tbilisi");
    private static readonly DateTimeOffset _midnight = new(2026, 3, 9, 20, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Markers_StandAtTheBucketTheyFallIn()
    {
        var hours = Enumerable.Range(0, 24).Select(hour => _midnight.AddHours(hour)).ToArray();

        var markers = NoteMarkers.For([Note(new(2026, 3, 10, 0, 0, 0, TimeSpan.Zero), true), Note(_midnight.AddMinutes(150), false)], hours, _tbilisi, Format());

        Assert.Equal([0, 2], markers.Select(static marker => marker.Index));
        Assert.Contains("2:30", markers[1].Moment, StringComparison.Ordinal);
        Assert.DoesNotContain(":", markers[0].Moment, StringComparison.Ordinal);
    }

    [Fact]
    public void Markers_BeforeTheChartAreLeftOut() =>
        Assert.Empty(NoteMarkers.For([Note(_midnight.AddDays(-1), false)], [_midnight], _tbilisi, Format()));

    private static Annotation Note(DateTimeOffset at, bool isAllDay) => new() { Note = "x", OccurredAt = at, IsAllDay = isAllDay };

    private static ReportFormat Format() => new(CultureInfo.GetCultureInfo("en"), _tbilisi, new("h", "m", "s", "K", "M", "B", "pts"));
}
