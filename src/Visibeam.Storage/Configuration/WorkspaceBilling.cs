using Visibeam.Domain.Plans;

namespace Visibeam.Storage.Configuration;

public sealed class WorkspaceBilling
{
    public Guid WorkspaceId { get; init; }

    public required string Plan { get; set; }

    public DateTimeOffset PlanSince { get; set; }

    public BillingState State { get; set; }

    public DateTimeOffset? PastDueSince { get; set; }

    public DateTimeOffset ChangedAt { get; set; }
}
