namespace Visibeam.Conformance.Scenarios;

public sealed class CaseEvent
{
    public string? At { get; set; }

    public string? After { get; set; }

    public required string Visitor { get; set; }

    public string? Ip { get; set; }

    public string Url { get; set; } = "/";

    public string? Host { get; set; }

    public string? Referrer { get; set; }

    public string? Title { get; set; }

    public string? Screen { get; set; }

    public string? Language { get; set; }

    public string? Name { get; set; }

    public string? Tag { get; set; }

    public string? Identity { get; set; }

    public bool Identify { get; set; }

    public Dictionary<string, object>? Properties { get; set; }

    public Dictionary<string, double>? Vitals { get; set; }

    public CaseRecording? Recorded { get; set; }

    public bool NewPage { get; set; }

    public int Sends { get; set; } = 1;
}
