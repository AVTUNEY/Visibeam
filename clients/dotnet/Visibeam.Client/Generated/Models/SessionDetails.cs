namespace Visibeam.Client;

public sealed record SessionDetails
{
    public required SessionProfile Profile { get; init; }

    public required IReadOnlyList<PropertyValue> Properties { get; init; }

    public required LinkedSessions Linked { get; init; }
}
