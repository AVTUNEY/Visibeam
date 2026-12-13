using Visibeam.Domain.Monitoring;

namespace Visibeam.Analytics.Errors;

public sealed record Occurrence
{
    public required Guid Id { get; init; }

    public required DateTimeOffset At { get; init; }

    public required Guid SessionId { get; init; }

    public Guid VisitId { get; init; }

    public required string Name { get; init; }

    public required string Message { get; init; }

    public string? Stack { get; init; }

    public IReadOnlyList<ErrorFrame> Frames { get; init; } = [];

    public IReadOnlyList<ErrorTag> Tags { get; init; } = [];

    public bool IsHandled { get; init; }

    public string? Release { get; init; }

    public string? Environment { get; init; }

    public required string Path { get; init; }

    public string? Hostname { get; init; }

    public string? Browser { get; init; }

    public string? OperatingSystem { get; init; }

    public string? Device { get; init; }

    public string? Screen { get; init; }

    public string? Country { get; init; }

    public string? City { get; init; }
}
