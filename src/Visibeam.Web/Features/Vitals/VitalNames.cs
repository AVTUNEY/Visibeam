using Microsoft.Extensions.Localization;
using Visibeam.Components.Controls;
using Visibeam.Components.Figures;
using Visibeam.Components.Formatting;
using Visibeam.Domain.Monitoring;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Vitals;

public sealed class VitalNames(IStringLocalizer<Text> text, ReportFormat format)
{
    private const string NoValue = "–";
    private const int MillisecondsPerSecond = 1_000;
    private const int ShiftDigits = 3;

    public static string Code(WebVital vital) => vital.ToString().ToUpperInvariant();

    public string Name(WebVital vital) => text[$"Vital{vital}"];

    public string About(WebVital vital)
    {
        var threshold = VitalThreshold.Of(vital);
        return $"{text[$"VitalAbout{vital}"]} {text["VitalThresholds", Value(vital, threshold.Good), Value(vital, threshold.Poor)]}";
    }

    public string Value(WebVital vital, double? value) => value switch
    {
        null => NoValue,
        0 => format.Number(0),
        { } shift when vital == WebVital.Cls => format.Number(Math.Round(shift, ShiftDigits)),
        { } large when large >= MillisecondsPerSecond => text["SecondsValue", format.Number(Math.Round(large / MillisecondsPerSecond, 2))],
        { } small => text["MillisecondsValue", format.Number(Math.Round(small))],
    };

    public string? Grade(VitalGrade? grade) => grade is null ? null : text[$"Grade{grade}"].Value;

    public static IconName? Icon(VitalGrade? grade) => grade switch
    {
        VitalGrade.Good => IconName.Check,
        VitalGrade.Fair => IconName.Minus,
        VitalGrade.Poor => IconName.Warning,
        _ => null,
    };

    public TableCell GradeCell(WebVital vital, double? value)
    {
        VitalGrade? grade = value is { } known ? VitalThreshold.Of(vital).Grade(known) : null;
        return new(Grade(grade) ?? NoValue, IsQuiet: grade is null, Icon: Icon(grade));
    }
}
