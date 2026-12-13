using Microsoft.EntityFrameworkCore;
using Npgsql;
using Visibeam.Domain.Boards;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Boards;

public sealed class BoardService(TenantSessions sessions, TimeProvider clock)
{
    private const string DashboardIndex = "boards_dashboard";

    public async Task<IReadOnlyList<Board>> ListAsync(WorkspaceAccess access, CancellationToken cancellationToken)
    {
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        return await Shared(session).AsNoTracking().OrderBy(static board => board.Name).ThenBy(static board => board.Id).ToListAsync(cancellationToken);
    }

    public async Task<Board?> FindAsync(WorkspaceAccess access, Guid boardId, CancellationToken cancellationToken)
    {
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        return await Shared(session).AsNoTracking().SingleOrDefaultAsync(board => board.Id == boardId, cancellationToken);
    }

    public async Task<BoardChange> CreateAsync(WorkspaceAccess access, BoardDraft draft, CancellationToken cancellationToken)
    {
        if (Check(access, draft) is var problem and not BoardProblem.None)
        {
            return new(null, problem);
        }

        await using var session = await sessions.OpenAsync(access, cancellationToken);
        return await AddAsync(session, draft, stored: null, cancellationToken);
    }

    public async Task<BoardChange> CloneAsync(WorkspaceAccess access, Guid boardId, string name, CancellationToken cancellationToken)
    {
        if (!access.CanManageSites)
        {
            return new(null, BoardProblem.NotAllowed);
        }

        await using var session = await sessions.OpenAsync(access, cancellationToken);
        if (await Shared(session).AsNoTracking().SingleOrDefaultAsync(board => board.Id == boardId, cancellationToken) is not { } original)
        {
            return new(null, BoardProblem.NotFound);
        }

        var draft = new BoardDraft(Shorten(name), original.Description, original.Layout);
        return Check(access, draft) is var problem and not BoardProblem.None
            ? new(null, problem)
            : await AddAsync(session, draft, original.Layout, cancellationToken);
    }

    public async Task<BoardChange> SaveAsync(
        WorkspaceAccess access, Guid boardId, BoardDraft draft, DateTimeOffset basedOn, CancellationToken cancellationToken)
    {
        if (Check(access, draft) is var problem and not BoardProblem.None)
        {
            return new(null, problem);
        }

        await using var session = await sessions.OpenAsync(access, cancellationToken);
        return await Shared(session).SingleOrDefaultAsync(item => item.Id == boardId, cancellationToken) is { } board
            ? await ChangeAsync(session, board, draft, basedOn, cancellationToken)
            : new(null, BoardProblem.NotFound);
    }

    public async Task<BoardProblem> DeleteAsync(WorkspaceAccess access, Guid boardId, CancellationToken cancellationToken)
    {
        if (!access.CanManageSites)
        {
            return BoardProblem.NotAllowed;
        }

        await using var session = await sessions.OpenAsync(access, cancellationToken);
        var deleted = await Shared(session).Where(board => board.Id == boardId).ExecuteDeleteAsync(cancellationToken);
        await session.CommitAsync(cancellationToken);
        return deleted == 0 ? BoardProblem.NotFound : BoardProblem.None;
    }

    public async Task<Board?> FindDashboardAsync(WorkspaceAccess access, CancellationToken cancellationToken)
    {
        if (access.PersonId is not { } personId)
        {
            return null;
        }

        await using var session = await sessions.OpenAsync(access, cancellationToken);
        return await session.Configuration.Boards.AsNoTracking().SingleOrDefaultAsync(board => board.PersonId == personId, cancellationToken);
    }

    public async Task<BoardChange> SaveDashboardAsync(
        WorkspaceAccess access, BoardLayout layout, DateTimeOffset? basedOn, CancellationToken cancellationToken)
    {
        if (access.PersonId is not { } personId)
        {
            return new(null, BoardProblem.NotAllowed);
        }

        if (BoardRules.Check(layout) is var problem and not BoardProblem.None)
        {
            return new(null, problem);
        }

        var draft = new BoardDraft("", "", layout);
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        return await session.Configuration.Boards.SingleOrDefaultAsync(board => board.PersonId == personId, cancellationToken) is { } dashboard
            ? await ChangeAsync(session, dashboard, draft, basedOn, cancellationToken)
            : await InsertAsync(session, draft, stored: null, personId, cancellationToken);
    }

    private static IQueryable<Board> Shared(TenantSession session) => session.Configuration.Boards.Where(static board => board.PersonId == null);

    private static BoardProblem Check(WorkspaceAccess access, BoardDraft draft) => access.CanManageSites ? BoardRules.Check(draft) : BoardProblem.NotAllowed;

    private static string Shorten(string name) => name.Length <= BoardRules.LongestName ? name : name[..BoardRules.LongestName];

    private async Task<BoardChange> AddAsync(TenantSession session, BoardDraft draft, BoardLayout? stored, CancellationToken cancellationToken) =>
        await Shared(session).CountAsync(cancellationToken) >= BoardRules.MostBoards
            ? new(null, BoardProblem.TooMany)
            : await InsertAsync(session, draft, stored, personId: null, cancellationToken);

    private async Task<BoardChange> InsertAsync(
        TenantSession session, BoardDraft draft, BoardLayout? stored, Guid? personId, CancellationToken cancellationToken)
    {
        if (await BoardRules.CheckPlacesAsync(session.Configuration, draft.Layout, stored, cancellationToken) is var problem and not BoardProblem.None)
        {
            return new(null, problem);
        }

        var now = clock.GetUtcNow();
        var board = new Board
        {
            Id = Guid.CreateVersion7(now),
            WorkspaceId = session.Access.WorkspaceId,
            PersonId = personId,
            Name = draft.Name.Trim(),
            Description = draft.Description.Trim(),
            Layout = draft.Layout,
            CreatedAt = now,
            UpdatedAt = now,
        };
        session.Configuration.Add(board);
        try
        {
            await session.CommitAsync(cancellationToken);
            return new(board, BoardProblem.None);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: DashboardIndex,
        })
        {
            return new(null, BoardProblem.Changed);
        }
    }

    private async Task<BoardChange> ChangeAsync(
        TenantSession session, Board board, BoardDraft draft, DateTimeOffset? basedOn, CancellationToken cancellationToken)
    {
        if (board.UpdatedAt != basedOn)
        {
            return new(null, BoardProblem.Changed);
        }

        if (await BoardRules.CheckPlacesAsync(session.Configuration, draft.Layout, board.Layout, cancellationToken) is var problem and not BoardProblem.None)
        {
            return new(null, problem);
        }

        board.Name = draft.Name.Trim();
        board.Description = draft.Description.Trim();
        board.Layout = draft.Layout;
        board.UpdatedAt = clock.GetUtcNow();
        try
        {
            await session.CommitAsync(cancellationToken);
            return new(board, BoardProblem.None);
        }
        catch (DbUpdateConcurrencyException)
        {
            return new(null, BoardProblem.Changed);
        }
    }
}
