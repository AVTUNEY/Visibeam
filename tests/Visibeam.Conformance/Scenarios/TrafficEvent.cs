namespace Visibeam.Conformance.Scenarios;

public sealed record TrafficEvent
{
    public required int Position { get; init; }

    public required DateTimeOffset At { get; init; }

    public required string VisitorKey { get; init; }

    public string? Ip { get; init; }

    public string? UserAgent { get; init; }

    public required string Host { get; init; }

    public required string Url { get; init; }

    public string? Referrer { get; init; }

    public string? Title { get; init; }

    public string? Screen { get; init; }

    public string? Language { get; init; }

    public string? Name { get; init; }

    public string? Tag { get; init; }

    public string? Identity { get; init; }

    public bool IsIdentify { get; init; }

    public IReadOnlyDictionary<string, object>? Properties { get; init; }

    public IReadOnlyDictionary<string, double>? Vitals { get; init; }

    public CaseRecording? Recorded { get; init; }

    public bool StartsPage { get; init; }

    public int Sends { get; init; } = 1;
}
