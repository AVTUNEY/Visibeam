using System.Globalization;
using Visibeam.Conformance.Products;
using Visibeam.Conformance.Scenarios;

namespace Visibeam.Conformance.Comparing;

public static class SessionFacts
{
    private const string None = "none";

    public static IEnumerable<(string Name, string Value)> Of(ReportAnswer answer) =>
        [.. Sessions(answer.Sessions), .. Weekly(answer), .. Realtime(answer.Realtime)];

    private static IEnumerable<(string Name, string Value)> Sessions(SessionAnswer? sessions)
    {
        if (sessions is null)
        {
            yield break;
        }

        yield return ("sessions.visitors", Text(sessions.Totals.Visitors));
        yield return ("sessions.visits", Text(sessions.Totals.Visits));
        yield return ("sessions.views", Text(sessions.Totals.Views));
        yield return ("sessions.events", Text(sessions.Totals.Events));
        yield return ("sessions.countries", Text(sessions.Totals.Countries));
        yield return ("sessions.found", Text(sessions.Found));
        foreach (var (position, row) in sessions.Rows.Index())
        {
            foreach (var (name, value) in Row(row))
            {
                yield return ($"sessions[{position + 1}].{name}", value);
            }
        }
    }

    private static IEnumerable<(string Name, string Value)> Row(SessionRecord row) =>
    [
        ("visits", Text(row.Visits)),
        ("views", Text(row.Views)),
        ("events", Text(row.Events)),
        ("first", Text(row.First)),
        ("last", Text(row.Last)),
        ("seconds", Text(row.Seconds)),
        ("activity", Text(row.Activity)),
        ("identity", row.Identity ?? None),
        ("browser", row.Browser ?? None),
        ("country", row.Country ?? None),
        ("referrer", row.Referrer ?? None),
        .. row.Properties.Select(static property => ($"property[{property.Key}]", property.Value)),
    ];

    private static IEnumerable<(string Name, string Value)> Weekly(ReportAnswer answer) =>
        answer.Weekly.Select(static hour => ($"weekly[{hour.Day} {hour.Hour:00}]", Text(hour.Visitors)));

    private static IEnumerable<(string Name, string Value)> Realtime(RealtimeAnswer? realtime) => realtime is null ? [] :
    [
        ("realtime.views", Text(realtime.Views)),
        ("realtime.visitors", Text(realtime.Visitors)),
        ("realtime.events", Text(realtime.Events)),
        ("realtime.countries", Text(realtime.Countries)),
        ("realtime.feed", Text(realtime.Feed)),
        .. realtime.Lists.SelectMany(static list => list.Value.Select(row => ($"realtime.{ListNames.Of(list.Key)}[{row.Value}]", Text(row.Visitors)))),
    ];

    private static string Text(long number) => number.ToString(CultureInfo.InvariantCulture);

    private static string Text(DateTimeOffset moment) => moment.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
}
