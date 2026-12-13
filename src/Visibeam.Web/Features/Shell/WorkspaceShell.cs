using Microsoft.Extensions.Localization;
using Visibeam.Domain.Plans;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Branding;
using Visibeam.Storage.Plans;
using Visibeam.Storage.Tenancy;
using Visibeam.Web.Features.Plans;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Shell;

public sealed class WorkspaceShell(WorkspaceBrands brands, PlanService plans, PlanWords words, TimeProvider clock, IStringLocalizer<Text> text)
{
    public async Task<ShellState> LoadAsync(WorkspaceAccess access, CancellationToken cancellationToken)
    {
        var brand = await brands.OfAsync(access.WorkspaceId, cancellationToken);
        var standing = await plans.StandingAsync(access, cancellationToken);
        var isWatched = standing.State == BillingState.PastDue || standing.Plan.MonthlyEvents is not null;
        var notice = isWatched && access.Allows(WorkspaceRight.ManageMembers)
            ? words.Notice(await plans.ReadAsync(access, cancellationToken), ReportFormats.In(TimeZoneInfo.Utc, text))
            : null;
        return new(access.WorkspaceId, brand, notice, !standing.MayOpen(clock.GetUtcNow()));
    }
}
