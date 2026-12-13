namespace Visibeam.Client;

public sealed record LinkedSession
{
    public required Guid Id { get; init; }

    public required SessionVisitor Visitor { get; init; }

    public required DateTimeOffset FirstSeenAt { get; init; }

    public required DateTimeOffset LastSeenAt { get; init; }
}
