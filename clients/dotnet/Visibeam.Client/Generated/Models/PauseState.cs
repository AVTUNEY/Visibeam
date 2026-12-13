namespace Visibeam.Client;

public sealed record PauseState
{
    public required bool IsPaused { get; init; }
}
