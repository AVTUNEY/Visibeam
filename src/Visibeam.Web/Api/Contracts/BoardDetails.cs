using System.ComponentModel;
using Visibeam.Storage.Configuration;

namespace Visibeam.Web.Api.Contracts;

internal sealed record BoardDetails(Guid Id, string Name, string Description, IReadOnlyList<BoardItem> Parts, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt)
{
    public static BoardDetails Of(Board board) =>
        new(board.Id, board.Name, board.Description, [.. board.Layout.Parts.Select(BoardItem.Of)], board.CreatedAt, board.UpdatedAt);
}
