namespace Visibeam.Analytics.Sessions;

public sealed record SessionVisitor
{
    public string? Identity { get; init; }

    public string? Country { get; init; }

    public string? Region { get; init; }

    public string? City { get; init; }

    public string? Device { get; init; }

    public string? Browser { get; init; }

    public string? OperatingSystem { get; init; }
}
