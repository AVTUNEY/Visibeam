namespace Visibeam.Web.Api.Contracts;

internal sealed record FunnelDraft(string Name, IReadOnlyList<GoalStep> Steps, int WindowMinutes, bool IsStrict = false);
