namespace Visibeam.Client;

public sealed record ErrorFrame
{
    public required string File { get; init; }

    public required string? Function { get; init; }

    public required int Line { get; init; }

    public required int Column { get; init; }
}
