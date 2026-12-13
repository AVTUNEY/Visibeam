using Visibeam.Domain.Plans;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Web.Billing;

public interface IBilling
{
    bool TakesPayments { get; }

    Task<string> BeginAsync(WorkspaceAccess access, Plan plan, CancellationToken cancellationToken);
}
