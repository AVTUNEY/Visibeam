namespace Visibeam.Client;

public sealed record Problem
{
    public required string Title { get; init; }

    public required int Status { get; init; }

    public required string Detail { get; init; }

    public required string Code { get; init; }
}
