namespace Visibeam.Analytics.Events;

public sealed record EventLogRow(
    Guid Id,
    Guid SessionId,
    DateTimeOffset At,
    string? Name,
    string Path,
    string? Country,
    string? City,
    string? Browser,
    string? Device,
    long Properties);
