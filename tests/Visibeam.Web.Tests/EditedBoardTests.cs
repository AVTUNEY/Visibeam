using Visibeam.Domain.Boards;
using Visibeam.Domain.Sites;
using Visibeam.Storage.Configuration;
using Visibeam.Web.Features.Boards;

namespace Visibeam.Web.Tests;

public sealed class EditedBoardTests
{
    private readonly BoardPart _first = new(Guid.NewGuid(), BoardPartKind.Words) { Words = "a" };
    private readonly BoardPart _second = new(Guid.NewGuid(), BoardPartKind.Words) { Words = "b" };

    [Fact]
    public void Undo_TakesBackOneChangeAfterTheOther()
    {
        var board = new EditedBoard(new() { Parts = [_first, _second] });
        board.Move(new(_second.Id, 0));
        board.Put(_first with { Width = BoardWidth.Full });
        board.Remove(_second.Id);
        Assert.Equal(BoardWidth.Full, Assert.Single(board.Parts).Width);

        board.Undo();
        Assert.Equal([_second, _first with { Width = BoardWidth.Full }], board.Parts);
        board.Undo();
        board.Undo();

        Assert.Equal([_first, _second], board.Parts);
        Assert.Equal((false, false), (board.CanUndo, board.IsChanged));
        board.Undo();
        Assert.Equal(2, board.Parts.Length);
    }

    [Fact]
    public void AChange_ThatChangesNothingIsNotRemembered()
    {
        var board = new EditedBoard(new() { Parts = [_first, _second] });
        board.Put(_first);
        board.Move(new(_first.Id, 0));
        Assert.False(board.CanUndo);
    }

    [Fact]
    public void Suggestion_IsMadeOfPartsTheSitesCanShow()
    {
        Assert.Empty(BoardSuggestion.Of([]).Parts);
        Site[] places = [Place(SiteKind.Website), Place(SiteKind.Website), Place(SiteKind.Link), Place(SiteKind.Pixel)];
        for (var count = 1; count <= places.Length; count++)
        {
            foreach (var order in new[] { places[..count], [.. places[..count].Reverse()] })
            {
                var parts = BoardSuggestion.Of(order).Parts;
                Assert.All(parts, part => Assert.True(BoardPartRules.IsComplete(part) && BoardPartRules.IsSuited(part, order.Single(place => place.Id == part.SiteId).Kind)));
                Assert.Equal(count, parts.DistinctBy(static part => part.SiteId).Count());
            }
        }
    }

    private static Site Place(SiteKind kind) => new() { Id = Guid.NewGuid(), Kind = kind, Name = "x", Domain = "" };
}
