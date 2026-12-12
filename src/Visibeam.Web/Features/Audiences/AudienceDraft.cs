using System.Globalization;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Configuration;

namespace Visibeam.Web.Features.Audiences;

public sealed class AudienceDraft
{
    public const string Custom = "custom";

    private const string DateFormat = "yyyy-MM-dd";

    public string Name { get; set; } = "";

    public CohortActionKind Action { get; set; } = CohortActionKind.Page;

    public string Value { get; set; } = "";

    public string Period { get; set; } = RangeSelection.Default.Code;

    public string FirstDay { get; set; } = "";

    public string LastDay { get; set; } = "";

    public CohortAction ToAction() => new(Action, Value.Trim());

    public RangeSelection? ToRange() => RangeSelection.Parse(Period == Custom ? $"{FirstDay}..{LastDay}" : Period);

    public static AudienceDraft From(Audience audience)
    {
        var range = RangeSelection.Parse(audience.Definition.Range) ?? RangeSelection.Default;
        return new()
        {
            Name = audience.Name,
            Action = audience.Definition.Action?.Kind ?? CohortActionKind.Page,
            Value = audience.Definition.Action?.Value ?? "",
            Period = range.Preset is null ? Custom : range.Code,
            FirstDay = range.Preset is null ? Text(range.First) : "",
            LastDay = range.Preset is null ? Text(range.Last) : "",
        };
    }

    private static string Text(DateOnly day) => day.ToString(DateFormat, CultureInfo.InvariantCulture);
}
