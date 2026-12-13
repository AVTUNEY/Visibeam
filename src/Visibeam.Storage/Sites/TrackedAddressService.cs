using Microsoft.EntityFrameworkCore;
using Npgsql;
using Visibeam.Domain.Sites;
using Visibeam.Storage.Auditing;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Plans;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Sites;

public sealed class TrackedAddressService(TenantSessions sessions, TimeProvider clock)
{
    private const string SlugIndex = "sites_slug";

    public async Task<IReadOnlyList<Site>> ListAsync(WorkspaceAccess access, SiteKind kind, CancellationToken cancellationToken)
    {
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        return await session.Configuration.Sites.AsNoTracking()
            .Where(site => site.Kind == kind)
            .OrderBy(static site => site.Name).ThenBy(static site => site.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<TrackedAddressChange> CreateAsync(WorkspaceAccess access, TrackedAddressDraft draft, CancellationToken cancellationToken)
    {
        var slug = string.IsNullOrWhiteSpace(draft.Slug) ? TrackedSlug.Create() : TrackedSlug.Normalize(draft.Slug);
        var destination = LinkDestination.Parse(draft.Destination);
        if (Validate(access, draft, slug, destination) is var problem and not TrackedAddressProblem.None)
        {
            return new(null, problem);
        }

        var now = clock.GetUtcNow();
        var site = new Site
        {
            Id = Guid.CreateVersion7(now),
            WorkspaceId = access.WorkspaceId,
            Kind = draft.Kind,
            Name = draft.Name.Trim(),
            Domain = Host(draft, destination),
            Slug = slug,
            Destination = Url(draft, destination),
            CreatedAt = now,
        };
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        if (await PlanLimits.CheckPaymentAsync(session, now, cancellationToken) != PlanProblem.None)
        {
            return new(null, TrackedAddressProblem.PaymentOverdue);
        }

        session.Configuration.Add(site);
        session.Record(now, new(AuditAction.SiteCreated, site.Name));
        return await SaveAsync(session, site, cancellationToken);
    }

    public async Task<TrackedAddressChange> ChangeAsync(
        WorkspaceAccess access, Guid siteId, TrackedAddressDraft draft, CancellationToken cancellationToken)
    {
        var slug = TrackedSlug.Normalize(draft.Slug);
        var destination = LinkDestination.Parse(draft.Destination);
        if (Validate(access, draft, slug, destination) is var problem and not TrackedAddressProblem.None)
        {
            return new(null, problem);
        }

        await using var session = await sessions.OpenAsync(access, cancellationToken);
        if (await session.Configuration.Sites.SingleOrDefaultAsync(item => item.Id == siteId && item.Kind == draft.Kind, cancellationToken) is not { } site)
        {
            return new(null, TrackedAddressProblem.NotFound);
        }

        var earlier = $"{site.Name}, {site.Slug}";
        site.Name = draft.Name.Trim();
        site.Domain = Host(draft, destination);
        site.Slug = slug;
        site.Destination = Url(draft, destination);
        session.Record(clock.GetUtcNow(), new(AuditAction.SiteChanged, site.Name, earlier, $"{site.Name}, {site.Slug}"));
        return await SaveAsync(session, site, cancellationToken);
    }

    private static async Task<TrackedAddressChange> SaveAsync(TenantSession session, Site site, CancellationToken cancellationToken)
    {
        try
        {
            await session.CommitAsync(cancellationToken);
            return new(site, TrackedAddressProblem.None);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: SlugIndex,
        })
        {
            return new(null, TrackedAddressProblem.SlugTaken);
        }
    }

    private static string Host(TrackedAddressDraft draft, LinkDestination? destination) => draft.Kind == SiteKind.Link ? destination!.Host : "";

    private static string? Url(TrackedAddressDraft draft, LinkDestination? destination) => draft.Kind == SiteKind.Link ? destination!.Url : null;

    private static TrackedAddressProblem Validate(WorkspaceAccess access, TrackedAddressDraft draft, string? slug, LinkDestination? destination) =>
        !access.CanManageSites ? TrackedAddressProblem.NotAllowed
        : draft.Kind == SiteKind.Website ? TrackedAddressProblem.NotFound
        : draft.Name.Trim().Length is 0 or > SiteService.LongestName ? TrackedAddressProblem.NameRequired
        : draft.Kind == SiteKind.Link && destination is null ? TrackedAddressProblem.InvalidDestination
        : slug is null ? TrackedAddressProblem.InvalidSlug
        : TrackedAddressProblem.None;
}
