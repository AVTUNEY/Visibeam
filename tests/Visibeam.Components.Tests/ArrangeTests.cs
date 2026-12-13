using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Visibeam.Components.Arranging;

namespace Visibeam.Components.Tests;

public sealed class ArrangeTests : BunitContext
{
    private static readonly ArrangeWords _words = new("Move {0}", "Help", "{0} taken {1}/{2}", "{0} moved {1}/{2}", "{0} placed {1}/{2}", "{0} back {1}/{2}");

    private readonly ArrangeItem<string>[] _items =
        [Item("a", 6), Item("b", 6), Item("c", 12), Item("d", 4), Item("e", 8)];

    private readonly List<ArrangeMove> _moves = [];

    public ArrangeTests() => JSInterop.Mode = JSRuntimeMode.Loose;

    [Fact]
    public async Task Keyboard_MovesAHeldCardAndSaysWhereItIs()
    {
        var cards = Show();
        await cards.Find("[aria-label='Move a']").ClickAsync(new MouseEventArgs());
        Assert.Equal("a taken 1/5", Said(cards));
        Assert.Equal("true", cards.Find("[aria-label='Move a']").GetAttribute("aria-pressed"));

        await PressAsync(cards, "a", "ArrowRight");
        Assert.Equal(("bacde", "a moved 2/5"), (Order(cards), Said(cards)));
        await PressAsync(cards, "a", "ArrowDown");
        Assert.Equal("bcade", Order(cards));
        Assert.Empty(_moves);

        await cards.Find("[aria-label='Move a']").ClickAsync(new MouseEventArgs());
        Assert.Equal("a placed 3/5", Said(cards));
        Assert.Equal(new ArrangeMove(_items[0].Id, 2), Assert.Single(_moves));
    }

    [Fact]
    public async Task Escape_PutsTheCardBack()
    {
        var cards = Show();
        await cards.Find("[aria-label='Move e']").ClickAsync(new MouseEventArgs());
        await PressAsync(cards, "e", "Home");
        Assert.Equal("eabcd", Order(cards));

        await PressAsync(cards, "e", "Escape");

        Assert.Equal(("abcde", "e back 5/5"), (Order(cards), Said(cards)));
        Assert.Empty(_moves);
    }

    [Fact]
    public async Task Keys_DoNothingToACardThatIsNotHeld()
    {
        var cards = Show();
        await PressAsync(cards, "a", "ArrowRight");
        Assert.Equal("abcde", Order(cards));
    }

    [Fact]
    public async Task Drop_ReportsTheNewPlaceOnce()
    {
        var cards = Show();
        await cards.InvokeAsync(() => cards.Instance.DropAsync(_items[4].Id, 1));
        await cards.InvokeAsync(() => cards.Instance.DropAsync(Guid.NewGuid(), 1));

        Assert.Equal("aebcd", Order(cards));
        Assert.Equal(new ArrangeMove(_items[4].Id, 1), Assert.Single(_moves));
    }

    [Fact]
    public void FixedCards_HaveNoControls()
    {
        var cards = Render<VbArrange<string>>(parameters => parameters
            .Add(item => item.Items, _items).Add(item => item.Label, "Board").Add(item => item.IsFixed, true).Add(item => item.Content, item => item.Name));

        Assert.Empty(cards.FindAll("button, [role=status]"));
        Assert.Equal("--columns: 12", cards.FindAll("li")[2].GetAttribute("style"));
    }

    [Theory]
    [InlineData(0, ArrangeStep.RowAbove, 0)]
    [InlineData(1, ArrangeStep.RowBelow, 2)]
    [InlineData(2, ArrangeStep.RowAbove, 0)]
    [InlineData(2, ArrangeStep.RowBelow, 3)]
    [InlineData(4, ArrangeStep.RowAbove, 2)]
    [InlineData(4, ArrangeStep.RowBelow, 4)]
    [InlineData(4, ArrangeStep.Later, 4)]
    [InlineData(1, ArrangeStep.Last, 4)]
    public void Steps_FollowTheRowsOnTheScreen(int from, ArrangeStep step, int expected) =>
        Assert.Equal(expected, ArrangeOrder.Target([6, 6, 12, 4, 8], from, step));

    private static ArrangeItem<string> Item(string name, int columns) => new(Guid.NewGuid(), name, columns, 1, name);

    private static string Order(IRenderedComponent<VbArrange<string>> cards) => string.Concat(cards.FindAll(".content").Select(static item => item.TextContent.Trim()));

    private static string Said(IRenderedComponent<VbArrange<string>> cards) => cards.Find("[role=status]").TextContent;

    private static Task PressAsync(IRenderedComponent<VbArrange<string>> cards, string name, string key) =>
        cards.Find($"[aria-label='Move {name}']").KeyDownAsync(new KeyboardEventArgs { Key = key });

    private IRenderedComponent<VbArrange<string>> Show() => Render<VbArrange<string>>(parameters => parameters
        .Add(item => item.Items, _items).Add(item => item.Label, "Board").Add(item => item.Words, _words)
        .Add(item => item.Content, item => item.Name).Add(item => item.OnMoved, _moves.Add));
}
