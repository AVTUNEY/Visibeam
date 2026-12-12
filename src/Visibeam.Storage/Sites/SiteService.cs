using Microsoft.EntityFrameworkCore;
using Visibeam.Domain.Sites;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Sites;

public sealed class SiteService(TenantSessions sessions, TimeProvider clock)
{
    private const int LongestName = 100;

    public async Task<IReadOnlyList<Site>> ListAsync(WorkspaceAccess access, CancellationToken cancellationToken)
    {
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        return await session.Configuration.Sites.AsNoTracking().OrderBy(static site => site.Name).ToListAsync(cancellationToken);
    }

    public async Task<Site?> FindAsync(WorkspaceAccess access, Guid siteId, CancellationToken cancellationToken)
    {
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        return await session.Configuration.Sites.AsNoTracking().SingleOrDefaultAsync(site => site.Id == siteId, cancellationToken);
    }

    public async Task<SiteCreation> CreateAsync(WorkspaceAccess access, string name, string domain, CancellationToken cancellationToken)
    {
        if (!access.CanManageSites)
        {
            return new(null, SiteProblem.NotAllowed);
        }

        var trimmed = name.Trim();
        if (trimmed.Length is 0 or > LongestName)
        {
            return new(null, SiteProblem.NameRequired);
        }

        if (SiteDomain.Normalize(domain) is not { } host)
        {
            return new(null, SiteProblem.InvalidDomain);
        }

        var now = clock.GetUtcNow();
        var site = new Site { Id = Guid.CreateVersion7(now), WorkspaceId = access.WorkspaceId, Name = trimmed, Domain = host, CreatedAt = now };
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        session.Configuration.Add(site);
        await session.CommitAsync(cancellationToken);
        return new(site, SiteProblem.None);
    }
}
