using Visibeam.Domain.Plans;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Web.Billing;

internal sealed class NoBilling : IBilling
{
    public bool TakesPayments => false;

    public Task<string> BeginAsync(WorkspaceAccess access, Plan plan, CancellationToken cancellationToken) => Task.FromResult(Paths.Plan(access.Slug));
}
