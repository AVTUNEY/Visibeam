namespace Visibeam.Client;

public sealed record IssueRow
{
    public required Issue Issue { get; init; }

    public required long Occurrences { get; init; }

    public required long Visits { get; init; }
}
