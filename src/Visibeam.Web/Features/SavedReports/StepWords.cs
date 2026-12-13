using Microsoft.Extensions.Localization;
using Visibeam.Domain.Behaviour;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.SavedReports;

public sealed class StepWords(IStringLocalizer<Text> text)
{
    private const string Arrow = " → ";
    private const int MinutesPerHour = 60;
    private const int MinutesPerDay = 24 * MinutesPerHour;

    public string Describe(SavedReportKind kind, SavedReportDefinition definition) => kind == SavedReportKind.Goal
        ? string.Concat(definition.Steps.Select(step => text[$"Action{step.Kind}Words", step.Value].Value))
        : string.Join(Arrow, definition.Steps.Select(static step => step.Value));

    public string Rules(SavedReportDefinition definition)
    {
        var rules = text["WindowWords", Duration(definition.WindowMinutes)].Value;
        return definition.IsStrict ? $"{rules}, {text["StrictWords"]}" : rules;
    }

    public string? Conditions(ReportStep step)
    {
        var conditions = step.ToConditions();
        return conditions.Count == 0 ? null : string.Join($" {text["And"]} ", conditions.Select(Describe));
    }

    private string Describe(PropertyFilter condition) => $"{condition.Key} {text[$"Property{condition.Operator}"]} {condition.Value}";

    private string Duration(int minutes) => minutes switch
    {
        _ when minutes % MinutesPerDay == 0 => Words(minutes / MinutesPerDay, "WindowDays"),
        _ when minutes % MinutesPerHour == 0 => Words(minutes / MinutesPerHour, "WindowHours"),
        _ => Words(minutes, "WindowMinutes"),
    };

    private string Words(int amount, string unit) => $"{amount} {text[unit].Value.ToLowerInvariant()}";
}
