namespace Visibeam.Analytics.Errors;

public sealed record OccurrenceRow(
    Guid Id,
    DateTimeOffset At,
    Guid SessionId,
    string Path,
    string? Browser,
    string? OperatingSystem,
    string? Release,
    string? Environment);
