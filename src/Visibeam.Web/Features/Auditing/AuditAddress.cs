using System.Globalization;
using Microsoft.AspNetCore.WebUtilities;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Auditing;

namespace Visibeam.Web.Features.Auditing;

public sealed record AuditAddress(string Path, AuditAction? Action, string? Person, DateOnly? First, DateOnly? Last, Guid? Workspace, AuditPosition? After)
{
    private const string DateFormat = "yyyy-MM-dd";
    private const char Separator = '_';
    private const int LongestName = 100;

    public static AuditAddress Parse(string path, IQueryCollection query) => new(
        path,
        Enum.TryParse<AuditAction>(query["action"], out var action) && Enum.IsDefined(action) ? action : null,
        query["person"].ToString() is { Length: > 0 and <= LongestName } person ? person : null,
        Day(query["first"]),
        Day(query["last"]),
        Guid.TryParse(query["workspace"], out var workspace) ? workspace : null,
        Position(query["after"]));

    public bool HasFilter => (Action, Person, First, Last, Workspace) != (null, null, null, null, null);

    public AuditFilter Filter(TimeZoneInfo zone) => new()
    {
        Action = Action,
        Person = Person,
        From = First is { } first ? LocalTime.StartOfDay(first, zone).ToUniversalTime() : null,
        Until = Last is { } last ? LocalTime.StartOfDay(last.AddDays(1), zone).ToUniversalTime() : null,
        WorkspaceId = Workspace,
        After = After,
    };

    public string Url(string path, AuditRow? after = null) => QueryHelpers.AddQueryString(
        path,
        new Dictionary<string, string?>
        {
            ["action"] = Action?.ToString(),
            ["person"] = Person,
            ["first"] = Text(First),
            ["last"] = Text(Last),
            ["workspace"] = Workspace?.ToString(),
            ["after"] = after is null ? null : $"{after.OccurredAt.UtcTicks}{Separator}{after.Id}",
        }.Where(static item => !string.IsNullOrEmpty(item.Value)));

    public static string? Text(DateOnly? day) => day?.ToString(DateFormat, CultureInfo.InvariantCulture);

    private static DateOnly? Day(string? text) =>
        DateOnly.TryParseExact(text, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) && day.Year is >= 2000 and < 2100 ? day : null;

    private static AuditPosition? Position(string? text) =>
        text?.Split(Separator) is [var ticks, var id]
        && long.TryParse(ticks, NumberStyles.None, CultureInfo.InvariantCulture, out var moment)
        && moment <= DateTimeOffset.MaxValue.UtcTicks
        && Guid.TryParse(id, out var entry)
            ? new(new(moment, TimeSpan.Zero), entry)
            : null;
}
