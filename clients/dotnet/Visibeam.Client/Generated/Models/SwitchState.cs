namespace Visibeam.Client;

public sealed record SwitchState
{
    public required bool IsOn { get; init; }
}
