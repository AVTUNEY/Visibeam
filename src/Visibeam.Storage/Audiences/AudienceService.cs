using Microsoft.EntityFrameworkCore;
using Visibeam.Domain.Audiences;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Sites;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Audiences;

public sealed class AudienceService(TenantSessions sessions, TimeProvider clock)
{
    private const int LongestName = 100;

    public async Task<IReadOnlyList<Audience>> ListAsync(WorkspaceAccess access, Guid siteId, CancellationToken cancellationToken)
    {
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        return await session.Configuration.Audiences.AsNoTracking()
            .Where(audience => audience.SiteId == siteId).OrderBy(static audience => audience.Name).ToListAsync(cancellationToken);
    }

    public async Task<AudienceChange> SaveAsync(
        WorkspaceAccess access, Guid siteId, Guid? audienceId, AudienceKind kind, string name, AudienceDefinition definition, CancellationToken cancellationToken)
    {
        var problem = Validate(access, kind, name, definition);
        if (problem != AudienceProblem.None)
        {
            return new(null, problem);
        }

        var now = clock.GetUtcNow();
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        if (!await SiteHold.TakeAsync(session, siteId, cancellationToken))
        {
            return new(null, AudienceProblem.NotFound);
        }

        var audience = audienceId is { } id
            ? await session.Configuration.Audiences.SingleOrDefaultAsync(item => item.Id == id && item.SiteId == siteId && item.Kind == kind, cancellationToken)
            : session.Configuration.Audiences.Add(new()
            {
                Id = Guid.CreateVersion7(now),
                WorkspaceId = access.WorkspaceId,
                SiteId = siteId,
                Kind = kind,
                Name = name,
                Definition = definition,
                CreatedAt = now,
            }).Entity;
        if (audience is null)
        {
            return new(null, AudienceProblem.NotFound);
        }

        audience.Name = name.Trim();
        audience.Definition = definition;
        audience.UpdatedAt = now;
        await session.CommitAsync(cancellationToken);
        return new(audience, AudienceProblem.None);
    }

    public async Task<AudienceProblem> DeleteAsync(WorkspaceAccess access, Guid siteId, Guid audienceId, CancellationToken cancellationToken)
    {
        if (!access.CanManageSites)
        {
            return AudienceProblem.NotAllowed;
        }

        await using var session = await sessions.OpenAsync(access, cancellationToken);
        var deleted = await session.Configuration.Audiences.Where(item => item.Id == audienceId && item.SiteId == siteId).ExecuteDeleteAsync(cancellationToken);
        await session.CommitAsync(cancellationToken);
        return deleted == 0 ? AudienceProblem.NotFound : AudienceProblem.None;
    }

    private static AudienceProblem Validate(WorkspaceAccess access, AudienceKind kind, string name, AudienceDefinition definition)
    {
        if (!access.CanManageSites)
        {
            return AudienceProblem.NotAllowed;
        }

        if (name.Trim().Length is 0 or > LongestName)
        {
            return AudienceProblem.NameRequired;
        }

        return kind switch
        {
            AudienceKind.Cohort when string.IsNullOrWhiteSpace(definition.Action?.Value) || definition.Range is null => AudienceProblem.ActionRequired,
            AudienceKind.Segment when definition.ToFilters().IsEmpty => AudienceProblem.FiltersRequired,
            _ => AudienceProblem.None,
        };
    }
}
