namespace Visibeam.Client;

public sealed record Period
{
    public required DateTimeOffset From { get; init; }

    public required DateTimeOffset Until { get; init; }

    public required string Zone { get; init; }
}
