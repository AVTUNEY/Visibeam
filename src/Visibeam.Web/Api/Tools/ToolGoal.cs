using Visibeam.Web.Api.Contracts;

namespace Visibeam.Web.Api.Tools;

internal sealed record ToolGoal(Goal Goal, GoalNumbers Now, GoalNumbers? Before);
