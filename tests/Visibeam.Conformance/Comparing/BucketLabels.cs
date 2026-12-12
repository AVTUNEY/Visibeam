using System.Globalization;
using Visibeam.Domain.Reporting;

namespace Visibeam.Conformance.Comparing;

public sealed class BucketLabels(BucketFormats formats)
{
    public string FromReference(string text, BucketUnit unit) =>
        DateTime.ParseExact(text, formats.Reference, CultureInfo.InvariantCulture).ToString(formats.Labels[unit], CultureInfo.InvariantCulture);

    public IReadOnlyList<string> FromInstants(IEnumerable<DateTimeOffset> starts, string zone, BucketUnit unit)
    {
        var clock = TimeZoneInfo.FindSystemTimeZoneById(zone);
        var seen = new Dictionary<string, int>(StringComparer.Ordinal);
        var labels = new List<string>();
        foreach (var start in starts)
        {
            var label = TimeZoneInfo.ConvertTime(start, clock).ToString(formats.Labels[unit], CultureInfo.InvariantCulture);
            seen[label] = seen.GetValueOrDefault(label) + 1;
            labels.Add(seen[label] == 1 ? label : $"{label} #{seen[label]}");
        }

        return labels;
    }
}
