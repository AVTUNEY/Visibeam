namespace Visibeam.Client;

public sealed record Buyer
{
    public required Guid SessionId { get; init; }

    public required SessionVisitor Visitor { get; init; }

    public required decimal Amount { get; init; }

    public required long Orders { get; init; }

    public required DateTimeOffset LastOrderAt { get; init; }
}
