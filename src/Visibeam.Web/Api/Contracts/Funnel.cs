using Visibeam.Storage.Configuration;

namespace Visibeam.Web.Api.Contracts;

internal sealed record Funnel(
    Guid Id, string Name, IReadOnlyList<GoalStep> Steps, int WindowMinutes, bool IsStrict, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt)
{
    public static Funnel Of(SavedReport report) => new(
        report.Id,
        report.Name,
        [.. report.Definition.Steps.Select(GoalStep.Of)],
        report.Definition.WindowMinutes,
        report.Definition.IsStrict,
        report.CreatedAt,
        report.UpdatedAt);
}
