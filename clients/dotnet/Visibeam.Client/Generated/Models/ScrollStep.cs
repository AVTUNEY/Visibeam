namespace Visibeam.Client;

public sealed record ScrollStep
{
    public required int Depth { get; init; }

    public required long Visits { get; init; }
}
