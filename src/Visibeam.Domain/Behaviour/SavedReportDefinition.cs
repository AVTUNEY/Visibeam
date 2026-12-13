namespace Visibeam.Domain.Behaviour;

public sealed record SavedReportDefinition
{
    public const int FewestSteps = 2;
    public const int MostSteps = 8;
    public const int MostConditions = 5;
    public const int LongestWindow = 90 * 24 * 60;

    public IReadOnlyList<ReportStep> Steps { get; init; } = [];

    public int WindowMinutes { get; init; }

    public bool IsStrict { get; init; }

    public static SavedReportDefinition Goal(ReportStep action) => new() { Steps = [action] };

    public static SavedReportDefinition Funnel(IReadOnlyList<ReportStep> steps, int windowMinutes, bool isStrict = false) =>
        new() { Steps = steps, WindowMinutes = windowMinutes, IsStrict = isStrict };
}
