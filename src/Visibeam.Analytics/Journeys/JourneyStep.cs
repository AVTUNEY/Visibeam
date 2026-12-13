namespace Visibeam.Analytics.Journeys;

public sealed record JourneyStep(bool IsEvent, string Name)
{
    internal const string PagePrefix = "page:";
    internal const string EventPrefix = "event:";

    public string Code => (IsEvent ? EventPrefix : PagePrefix) + Name;

    public static JourneyStep? Parse(string? code) => code switch
    {
        not null when code.StartsWith(PagePrefix, StringComparison.Ordinal) => new(false, code[PagePrefix.Length..]),
        not null when code.StartsWith(EventPrefix, StringComparison.Ordinal) => new(true, code[EventPrefix.Length..]),
        _ => null,
    };

    internal static JourneyStep Read(string code) => Parse(code) ?? throw new FormatException("The step has no kind.");
}
