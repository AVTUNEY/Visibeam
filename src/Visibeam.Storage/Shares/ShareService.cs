using Microsoft.EntityFrameworkCore;
using Npgsql;
using Visibeam.Domain.Sharing;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Accounts;
using Visibeam.Storage.Auditing;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Shares;

public sealed class ShareService(TenantSessions sessions, ShareSignal signal, TimeProvider clock)
{
    private const string SlugIndex = "shares_slug";

    private readonly Passwords _passwords = new();

    public async Task<IReadOnlyList<Share>> ListAsync(WorkspaceAccess access, Guid siteId, CancellationToken cancellationToken)
    {
        if (!access.Allows(WorkspaceRight.ShareReports))
        {
            return [];
        }

        await using var session = await sessions.OpenAsync(access, cancellationToken);
        return await session.Configuration.Shares.AsNoTracking()
            .Where(share => share.SiteId == siteId)
            .OrderBy(static share => share.Name).ThenBy(static share => share.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<ShareChange> SaveAsync(WorkspaceAccess access, Guid siteId, Guid? shareId, ShareDraft draft, CancellationToken cancellationToken)
    {
        if ((access.Allows(WorkspaceRight.ShareReports) ? ShareRules.Check(draft) : ShareProblem.NotAllowed) is var problem and not ShareProblem.None)
        {
            return new(null, problem);
        }

        await using var session = await sessions.OpenAsync(access, cancellationToken);
        var shares = session.Configuration.Shares;
        if (!await session.Configuration.Sites.AnyAsync(site => site.Id == siteId, cancellationToken))
        {
            return new(null, ShareProblem.NotFound);
        }

        if (shareId is null && await shares.CountAsync(item => item.SiteId == siteId, cancellationToken) >= ShareRules.MostShares)
        {
            return new(null, ShareProblem.TooMany);
        }

        var share = shareId is { } id
            ? await shares.SingleOrDefaultAsync(item => item.Id == id && item.SiteId == siteId, cancellationToken)
            : shares.Add(Create(access, siteId, draft)).Entity;
        if (share is null)
        {
            return new(null, ShareProblem.NotFound);
        }

        var earlier = shareId is null ? null : share.Name;
        Apply(draft, share);
        session.Record(share.UpdatedAt, new(shareId is null ? AuditAction.ShareCreated : AuditAction.ShareChanged, share.Name, earlier == share.Name ? null : earlier));
        return await CommitAsync(session, share, cancellationToken);
    }

    public Task<ShareProblem> SwitchAsync(WorkspaceAccess access, Guid siteId, Guid shareId, bool isOn, CancellationToken cancellationToken) =>
        TouchAsync(
            access, siteId, shareId, isOn ? AuditAction.ShareSwitchedOn : AuditAction.ShareSwitchedOff, (session, share) => Touch(share).IsOn = isOn, cancellationToken);

    public Task<ShareProblem> DeleteAsync(WorkspaceAccess access, Guid siteId, Guid shareId, CancellationToken cancellationToken) =>
        TouchAsync(access, siteId, shareId, AuditAction.ShareDeleted, static (session, share) => session.Configuration.Remove(share), cancellationToken);

    private async Task<ShareProblem> TouchAsync(
        WorkspaceAccess access, Guid siteId, Guid shareId, AuditAction action, Action<TenantSession, Share> change, CancellationToken cancellationToken)
    {
        if (!access.Allows(WorkspaceRight.ShareReports))
        {
            return ShareProblem.NotAllowed;
        }

        await using var session = await sessions.OpenAsync(access, cancellationToken);
        if (await session.Configuration.Shares.SingleOrDefaultAsync(item => item.Id == shareId && item.SiteId == siteId, cancellationToken) is not { } share)
        {
            return ShareProblem.NotFound;
        }

        change(session, share);
        session.Record(clock.GetUtcNow(), new(action, share.Name));
        await session.CommitAsync(cancellationToken);
        signal.Raise(shareId);
        return ShareProblem.None;
    }

    private async Task<ShareChange> CommitAsync(TenantSession session, Share share, CancellationToken cancellationToken)
    {
        try
        {
            await session.CommitAsync(cancellationToken);
            signal.Raise(share.Id);
            return new(share, ShareProblem.None);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: SlugIndex,
        })
        {
            return new(null, ShareProblem.SlugTaken);
        }
    }

    private void Apply(ShareDraft draft, Share share)
    {
        share.Name = draft.Name.Trim();
        share.Slug = ShareToken.Normalize(draft.Slug) ?? share.Slug;
        share.PasswordHash = !string.IsNullOrEmpty(draft.Password) ? _passwords.Hash(draft.Password) : draft.RemovesPassword ? null : share.PasswordHash;
        share.LastDay = draft.LastDay;
        share.Range = ShareRules.Range(draft);
        share.AllowsFilters = draft.AllowsFilters;
        share.ShowsNotes = draft.ShowsNotes;
        share.Theme = draft.Theme;
        share.Sections = ShareRules.Sections(draft);
        share.Properties = ShareRules.Properties(draft);
        share.FrameOrigins = ShareRules.FrameOrigins(draft);
        Touch(share);
    }

    private Share Touch(Share share)
    {
        share.Revision++;
        share.UpdatedAt = clock.GetUtcNow();
        return share;
    }

    private Share Create(WorkspaceAccess access, Guid siteId, ShareDraft draft)
    {
        var now = clock.GetUtcNow();
        return new()
        {
            Id = Guid.CreateVersion7(now),
            WorkspaceId = access.WorkspaceId,
            Kind = SharedKind.Site,
            SiteId = siteId,
            Name = draft.Name,
            Slug = ShareToken.Create(),
            TimeZone = draft.TimeZone,
            IsOn = true,
            CreatedAt = now,
        };
    }
}
