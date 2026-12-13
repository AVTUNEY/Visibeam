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

    public async Task<IReadOnlyList<Share>> ListAsync(WorkspaceAccess access, SharedTarget target, CancellationToken cancellationToken)
    {
        if (!access.Allows(WorkspaceRight.ShareReports))
        {
            return [];
        }

        await using var session = await sessions.OpenAsync(access, cancellationToken);
        return await target.Of(session.Configuration.Shares).AsNoTracking()
            .OrderBy(static share => share.Name).ThenBy(static share => share.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<ShareChange> SaveAsync(WorkspaceAccess access, SharedTarget target, Guid? shareId, ShareDraft draft, CancellationToken cancellationToken)
    {
        if ((access.Allows(WorkspaceRight.ShareReports) ? ShareRules.Check(target.Kind, draft) : ShareProblem.NotAllowed) is var problem and not ShareProblem.None)
        {
            return new(null, problem);
        }

        await using var session = await sessions.OpenAsync(access, cancellationToken);
        var shares = target.Of(session.Configuration.Shares);
        if (!await ExistsAsync(session, target, cancellationToken))
        {
            return new(null, ShareProblem.NotFound);
        }

        if (shareId is null && await shares.CountAsync(cancellationToken) >= ShareRules.MostShares)
        {
            return new(null, ShareProblem.TooMany);
        }

        var share = shareId is { } id
            ? await shares.SingleOrDefaultAsync(item => item.Id == id, cancellationToken)
            : session.Configuration.Shares.Add(Create(access, target, draft)).Entity;
        if (share is null)
        {
            return new(null, ShareProblem.NotFound);
        }

        var earlier = shareId is null ? null : share.Name;
        Apply(draft, share);
        session.Record(share.UpdatedAt, new(shareId is null ? AuditAction.ShareCreated : AuditAction.ShareChanged, share.Name, earlier == share.Name ? null : earlier));
        return await CommitAsync(session, share, cancellationToken);
    }

    public Task<ShareProblem> SwitchAsync(WorkspaceAccess access, SharedTarget target, Guid shareId, bool isOn, CancellationToken cancellationToken) =>
        TouchAsync(
            access, target, shareId, isOn ? AuditAction.ShareSwitchedOn : AuditAction.ShareSwitchedOff, (session, share) => Touch(share).IsOn = isOn, cancellationToken);

    public Task<ShareProblem> DeleteAsync(WorkspaceAccess access, SharedTarget target, Guid shareId, CancellationToken cancellationToken) =>
        TouchAsync(access, target, shareId, AuditAction.ShareDeleted, static (session, share) => session.Configuration.Remove(share), cancellationToken);

    private static Task<bool> ExistsAsync(TenantSession session, SharedTarget target, CancellationToken cancellationToken) => target.Kind == SharedKind.Site
        ? session.Configuration.Sites.AnyAsync(site => site.Id == target.Id, cancellationToken)
        : session.Configuration.Boards.AnyAsync(board => board.Id == target.Id && board.PersonId == null, cancellationToken);

    private async Task<ShareProblem> TouchAsync(
        WorkspaceAccess access, SharedTarget target, Guid shareId, AuditAction action, Action<TenantSession, Share> change, CancellationToken cancellationToken)
    {
        if (!access.Allows(WorkspaceRight.ShareReports))
        {
            return ShareProblem.NotAllowed;
        }

        await using var session = await sessions.OpenAsync(access, cancellationToken);
        if (await target.Of(session.Configuration.Shares).SingleOrDefaultAsync(item => item.Id == shareId, cancellationToken) is not { } share)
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
        share.AllowsFilters = draft.AllowsFilters && share.Kind == SharedKind.Site;
        share.ShowsNotes = draft.ShowsNotes && share.Kind == SharedKind.Site;
        share.Theme = draft.Theme;
        share.Sections = ShareRules.Sections(share.Kind, draft);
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

    private Share Create(WorkspaceAccess access, SharedTarget target, ShareDraft draft)
    {
        var now = clock.GetUtcNow();
        return new()
        {
            Id = Guid.CreateVersion7(now),
            WorkspaceId = access.WorkspaceId,
            Kind = target.Kind,
            SiteId = target.Kind == SharedKind.Site ? target.Id : null,
            BoardId = target.Kind == SharedKind.Board ? target.Id : null,
            Name = draft.Name,
            Slug = ShareToken.Create(),
            TimeZone = draft.TimeZone,
            IsOn = true,
            CreatedAt = now,
        };
    }
}
