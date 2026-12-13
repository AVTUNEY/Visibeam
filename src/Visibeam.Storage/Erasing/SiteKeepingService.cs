using Microsoft.EntityFrameworkCore;
using Visibeam.Domain.Plans;
using Visibeam.Storage.Auditing;
using Visibeam.Storage.Plans;
using Visibeam.Storage.Sites;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Erasing;

public sealed class SiteKeepingService(TenantSessions sessions, WorkSignal<DataTrim> trims, TimeProvider clock)
{
    public const int LongestDays = 3650;

    public async Task<SiteKeeping?> ReadAsync(WorkspaceAccess access, Guid siteId, CancellationToken cancellationToken)
    {
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        var site = await session.Configuration.Sites.AsNoTracking().SingleOrDefaultAsync(item => item.Id == siteId, cancellationToken);
        return site is null ? null : new(site.KeptDays, (await PlanLimits.ReadAsync(session, cancellationToken)).Plan.KeptDays);
    }

    public async Task<SiteProblem> ChangeAsync(WorkspaceAccess access, Guid siteId, int? days, CancellationToken cancellationToken)
    {
        if (!access.CanManageSites || days is < PlanCatalogue.ShortestKeptDays or > LongestDays)
        {
            return SiteProblem.NotAllowed;
        }

        await using (var session = await sessions.OpenAsync(access, cancellationToken))
        {
            if (await session.Configuration.Sites.SingleOrDefaultAsync(item => item.Id == siteId, cancellationToken) is not { } site)
            {
                return SiteProblem.NotFound;
            }

            if (site.KeptDays == days)
            {
                return SiteProblem.None;
            }

            session.Record(clock.GetUtcNow(), new(AuditAction.SiteKeepingChanged, site.Name, $"{site.KeptDays}", $"{days}"));
            site.KeptDays = days;
            await session.CommitAsync(cancellationToken);
        }

        trims.Wake();
        return SiteProblem.None;
    }
}
