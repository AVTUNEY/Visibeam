using System.ComponentModel;
using Visibeam.Domain.Boards;
using Visibeam.Storage.Boards;
using Visibeam.Storage.Configuration;
using Visibeam.Web.Api.Contracts;

namespace Visibeam.Web.Api.Configuration;

internal static class BoardEndpoints
{
    public static void MapBoards(this RouteGroupBuilder workspace)
    {
        var boards = workspace.MapGroup("/boards").WithTags("Boards");
        boards.MapGet("", ListAsync).WithName("listBoards").Produces<Listing<BoardDetails>>();
        boards.MapPost("", CreateAsync).WithName("createBoard").Creates<BoardDetails>();
        boards.MapGet("/{boardId:guid}", FindAsync).WithName("getBoard").Produces<BoardDetails>();
        boards.MapPut("/{boardId:guid}", ChangeAsync).WithName("changeBoard").Produces<BoardDetails>();
        boards.MapPost("/{boardId:guid}/copy", CopyAsync).WithName("copyBoard").Creates<BoardDetails>();
        boards.MapDelete("/{boardId:guid}", static async (Guid boardId, HttpContext http, BoardService service) =>
            Saving.Done(await service.DeleteAsync(http.Workspace(), boardId, http.RequestAborted))).WithName("deleteBoard").Removes();
        var dashboard = workspace.MapGroup("/dashboard").WithTags("Boards");
        dashboard.MapGet("", DashboardAsync).WithName("getDashboard").Produces<BoardDetails>();
        dashboard.MapPut("", ChangeDashboardAsync).WithName("changeDashboard").Produces<BoardDetails>();
    }

    private static async Task<IResult> ListAsync(HttpContext http, BoardService boards) =>
        Results.Ok(new Listing<BoardDetails>([.. (await boards.ListAsync(http.Workspace(), http.RequestAborted)).Select(BoardDetails.Of)]));

    private static async Task<IResult> FindAsync(Guid boardId, HttpContext http, BoardService boards) =>
        await boards.FindAsync(http.Workspace(), boardId, http.RequestAborted) is { } board ? Results.Ok(BoardDetails.Of(board)) : ApiProblems.NotFound;

    private static async Task<IResult> CreateAsync(NewBoard draft, HttpContext http, BoardService boards)
    {
        var change = await boards.CreateAsync(http.Workspace(), new(draft.Name, draft.Description ?? "", Layout(draft.Parts)), http.RequestAborted);
        return Saving.Answer(change.Problem, change.Board, BoardDetails.Of, StatusCodes.Status201Created);
    }

    private static async Task<IResult> ChangeAsync(Guid boardId, BoardEdit draft, HttpContext http, BoardService boards)
    {
        var change = await boards.SaveAsync(http.Workspace(), boardId, new(draft.Name, draft.Description ?? "", Layout(draft.Parts)), draft.BasedOn, http.RequestAborted);
        return Saving.Answer(change.Problem, change.Board, BoardDetails.Of);
    }

    private static async Task<IResult> CopyAsync(Guid boardId, CopyName copy, HttpContext http, BoardService boards)
    {
        var change = await boards.CloneAsync(http.Workspace(), boardId, copy.Name, http.RequestAborted);
        return Saving.Answer(change.Problem, change.Board, BoardDetails.Of, StatusCodes.Status201Created);
    }

    private static async Task<IResult> DashboardAsync(HttpContext http, BoardService boards) =>
        await boards.FindDashboardAsync(http.Workspace(), http.RequestAborted) is { } board ? Results.Ok(BoardDetails.Of(board)) : ApiProblems.NotFound;

    private static async Task<IResult> ChangeDashboardAsync(DashboardEdit draft, HttpContext http, BoardService boards)
    {
        var change = await boards.SaveDashboardAsync(http.Workspace(), Layout(draft.Parts), draft.BasedOn, http.RequestAborted);
        return Saving.Answer(change.Problem, change.Board, BoardDetails.Of);
    }

    private static BoardLayout Layout(IReadOnlyList<BoardItem>? parts) => new() { Parts = [.. (parts ?? []).Select(static part => part.ToPart())] };
}
