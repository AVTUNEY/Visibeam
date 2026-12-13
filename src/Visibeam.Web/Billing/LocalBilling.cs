using Visibeam.Domain.Plans;
using Visibeam.Storage.Plans;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Web.Billing;

public sealed class LocalBilling(PlanService plans) : IBilling
{
    public bool TakesPayments => true;

    public Task<string> BeginAsync(WorkspaceAccess access, Plan plan, CancellationToken cancellationToken) =>
        Task.FromResult(Paths.PretendPayment(access.Slug, plan.Code));

    public Task<PlanProblem> PayAsync(WorkspaceAccess access, Plan plan, CancellationToken cancellationToken) => plans.ChooseAsync(access, plan, cancellationToken);

    public Task<PlanProblem> FailAsync(WorkspaceAccess access, CancellationToken cancellationToken) => plans.MarkPastDueAsync(access, cancellationToken);
}
