using Microsoft.EntityFrameworkCore;
using Visibeam.Domain.Sites;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Erasing;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Sites;

public sealed class SiteService(TenantSessions sessions, ErasureSignal erasures, TimeProvider clock)
{
    internal const int LongestName = 100;

    public async Task<IReadOnlyList<Site>> ListAsync(WorkspaceAccess access, CancellationToken cancellationToken)
    {
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        return await session.Configuration.Sites.AsNoTracking()
            .Where(static site => site.Kind == SiteKind.Website)
            .OrderBy(static site => site.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<Site?> FindAsync(WorkspaceAccess access, Guid siteId, CancellationToken cancellationToken)
    {
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        return await session.Configuration.Sites.AsNoTracking().SingleOrDefaultAsync(site => site.Id == siteId, cancellationToken);
    }

    public async Task<SiteCreation> CreateAsync(WorkspaceAccess access, string name, string domain, CancellationToken cancellationToken)
    {
        if (Validate(access, name) is var problem and not SiteProblem.None)
        {
            return new(null, problem);
        }

        if (SiteDomain.Normalize(domain) is not { } host)
        {
            return new(null, SiteProblem.InvalidDomain);
        }

        var now = clock.GetUtcNow();
        var site = new Site { Id = Guid.CreateVersion7(now), WorkspaceId = access.WorkspaceId, Name = name.Trim(), Domain = host, CreatedAt = now };
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        session.Configuration.Add(site);
        await session.CommitAsync(cancellationToken);
        return new(site, SiteProblem.None);
    }

    public async Task<SiteProblem> ChangeAsync(
        WorkspaceAccess access, Guid siteId, string name, string domain, CancellationToken cancellationToken)
    {
        if (Validate(access, name) is var problem and not SiteProblem.None)
        {
            return problem;
        }

        if (SiteDomain.Normalize(domain) is not { } host)
        {
            return SiteProblem.InvalidDomain;
        }

        await using var session = await sessions.OpenAsync(access, cancellationToken);
        if (await session.Configuration.Sites.SingleOrDefaultAsync(site => site.Id == siteId && site.Kind == SiteKind.Website, cancellationToken) is not { } site)
        {
            return SiteProblem.NotFound;
        }

        site.Name = name.Trim();
        site.Domain = host;
        await session.CommitAsync(cancellationToken);
        return SiteProblem.None;
    }

    public Task<SiteProblem> ResetAsync(WorkspaceAccess access, Guid siteId, string typedName, CancellationToken cancellationToken) =>
        RequestErasureAsync(access, siteId, typedName, (site, now) => site.ResetRequestedAt = now, cancellationToken);

    public Task<SiteProblem> DeleteAsync(WorkspaceAccess access, Guid siteId, string typedName, CancellationToken cancellationToken) =>
        RequestErasureAsync(access, siteId, typedName, (site, now) => site.DeletedAt = now, cancellationToken);

    private async Task<SiteProblem> RequestErasureAsync(
        WorkspaceAccess access, Guid siteId, string typedName, Action<Site, DateTimeOffset> request, CancellationToken cancellationToken)
    {
        if (!access.CanManageSites)
        {
            return SiteProblem.NotAllowed;
        }

        await using var session = await sessions.OpenAsync(access, cancellationToken);
        if (await session.Configuration.Sites.SingleOrDefaultAsync(site => site.Id == siteId, cancellationToken) is not { } site)
        {
            return SiteProblem.NotFound;
        }

        if (typedName.Trim() != site.Name)
        {
            return SiteProblem.NameDoesNotMatch;
        }

        request(site, ToStoredPrecision(clock.GetUtcNow()));
        await session.CommitAsync(cancellationToken);
        erasures.Wake();
        return SiteProblem.None;
    }

    private static DateTimeOffset ToStoredPrecision(DateTimeOffset moment) => moment.AddTicks(-(moment.Ticks % TimeSpan.TicksPerMicrosecond));

    private static SiteProblem Validate(WorkspaceAccess access, string name) =>
        !access.CanManageSites ? SiteProblem.NotAllowed : name.Trim().Length is 0 or > LongestName ? SiteProblem.NameRequired : SiteProblem.None;
}
