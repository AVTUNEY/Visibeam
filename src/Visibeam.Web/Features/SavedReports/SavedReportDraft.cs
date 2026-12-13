using System.Globalization;
using Visibeam.Domain.Behaviour;
using Visibeam.Storage.Configuration;

namespace Visibeam.Web.Features.SavedReports;

public sealed class SavedReportDraft
{
    public string Name { get; set; } = "";

    public List<StepDraft> Steps { get; private init; } = [];

    public string Window { get; set; } = "1";

    public WindowUnit Unit { get; set; } = WindowUnit.Hours;

    public bool IsStrict { get; set; }

    public static SavedReportDraft New(SavedReportKind kind) => new() { Steps = kind == SavedReportKind.Goal ? [new()] : [new(), new()] };

    public static SavedReportDraft From(SavedReport report)
    {
        var minutes = report.Definition.WindowMinutes;
        var unit = minutes == 0 ? WindowUnit.Hours : Enum.GetValues<WindowUnit>().Last(unit => minutes % (int)unit == 0);
        return new()
        {
            Name = report.Name,
            Steps = [.. report.Definition.Steps.Select(StepDraft.From)],
            Window = (Math.Max((int)unit, minutes) / (int)unit).ToString(CultureInfo.InvariantCulture),
            Unit = unit,
            IsStrict = report.Definition.IsStrict,
        };
    }

    public SavedReportDefinition ToDefinition(SavedReportKind kind)
    {
        ReportStep[] steps = [.. Steps.Select(static step => step.ToStep())];
        return kind == SavedReportKind.Goal ? new() { Steps = steps } : SavedReportDefinition.Funnel(steps, Minutes(), IsStrict);
    }

    public void Move(int index, int by)
    {
        var step = Steps[index];
        Steps.RemoveAt(index);
        Steps.Insert(index + by, step);
    }

    private int Minutes() =>
        int.TryParse(Window, NumberStyles.None, CultureInfo.InvariantCulture, out var amount) && amount <= SavedReportDefinition.LongestWindow
            ? (int)Math.Min((long)amount * (int)Unit, int.MaxValue)
            : 0;
}
