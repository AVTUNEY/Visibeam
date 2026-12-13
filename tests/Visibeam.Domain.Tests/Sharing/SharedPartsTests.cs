using Visibeam.Domain.Boards;
using Visibeam.Domain.Sharing;

namespace Visibeam.Domain.Tests.Sharing;

public sealed class SharedPartsTests
{
    private static readonly Guid _report = Guid.NewGuid();

    private static readonly Dictionary<Guid, IReadOnlyList<string>> _conditions = new() { [_report] = ["plan", "seats"] };

    [Fact]
    public void UnknownKinds_AreNotShared() =>
        Assert.Equal(
            [BoardPartKind.Words],
            Released([new(Guid.NewGuid(), BoardPartKind.Words), new(Guid.NewGuid(), (BoardPartKind)99), new(Guid.NewGuid(), (BoardPartKind)0)]));

    [Theory]
    [InlineData(new string[0], new BoardPartKind[0])]
    [InlineData(new[] { "price" }, new[] { BoardPartKind.Property })]
    [InlineData(new[] { "plan" }, new BoardPartKind[0])]
    [InlineData(new[] { "plan", "seats" }, new[] { BoardPartKind.Goal })]
    public void PartsThatAskForAProperty_NeedItsRelease(string[] properties, BoardPartKind[] expected) =>
        Assert.Equal(
            expected,
            Released(
                [
                    new(Guid.NewGuid(), BoardPartKind.Property) { Event = "buy", Property = "price" },
                    new(Guid.NewGuid(), BoardPartKind.Goal) { ReportId = _report },
                ],
                properties));

    private static IEnumerable<BoardPartKind> Released(BoardPart[] parts, params string[] properties) =>
        SharedParts.Released(new() { Parts = parts }, properties, _conditions).Parts.Select(static part => part.Kind);
}
