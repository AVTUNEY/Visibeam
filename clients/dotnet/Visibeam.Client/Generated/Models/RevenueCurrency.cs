namespace Visibeam.Client;

public sealed record RevenueCurrency
{
    public required string Code { get; init; }

    public required long Orders { get; init; }
}
