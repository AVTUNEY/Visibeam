namespace Visibeam.Client;

public sealed record ClickedElement
{
    public required string Element { get; init; }

    public required long Clicks { get; init; }

    public required long Visits { get; init; }
}
