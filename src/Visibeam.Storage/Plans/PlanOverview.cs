using Visibeam.Domain.Plans;

namespace Visibeam.Storage.Plans;

public sealed record PlanOverview(PlanStanding Standing, EventUsage Usage, int Sites, int Members);
