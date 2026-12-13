namespace Visibeam.Components.Recording;

public sealed record ReplayWords
{
    public required string Frame { get; init; }

    public required string Play { get; init; }

    public required string Pause { get; init; }

    public required string Position { get; init; }

    public required string Speed { get; init; }

    public required string SkipIdle { get; init; }

    public required string Happenings { get; init; }

    public required string Click { get; init; }

    public required string Input { get; init; }

    public required string Loading { get; init; }

    public required string Ready { get; init; }

    public required string Failed { get; init; }
}
