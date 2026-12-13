using System.Globalization;
using Visibeam.Storage.Keys;

namespace Visibeam.Web.Features.Keys;

public sealed class NewKey
{
    public const string Read = "read";
    public const string Change = "change";

    private const string DayFormat = "yyyy-MM-dd";

    public string? Name { get; set; }

    public string? Rights { get; set; }

    public string? LastDay { get; set; }

    public List<Guid>? Workspaces { get; set; }

    internal KeyDraft Describe(TimeZoneInfo zone) => new(Name ?? "", Rights == Change, Workspaces ?? [], End(zone));

    private DateTimeOffset? End(TimeZoneInfo zone)
    {
        if (string.IsNullOrWhiteSpace(LastDay))
        {
            return null;
        }

        if (!DateOnly.TryParseExact(LastDay, DayFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) || day == DateOnly.MaxValue)
        {
            return DateTimeOffset.MinValue;
        }

        var midnight = day.AddDays(1).ToDateTime(TimeOnly.MinValue);
        return new DateTimeOffset(midnight, zone.GetUtcOffset(midnight)).ToUniversalTime();
    }
}
