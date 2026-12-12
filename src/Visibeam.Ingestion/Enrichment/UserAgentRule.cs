namespace Visibeam.Ingestion.Enrichment;

internal readonly record struct UserAgentRule(string Name, string Token, string? Without = null, string? Also = null)
{
    public bool Matches(string userAgent) =>
        userAgent.Contains(Token, StringComparison.OrdinalIgnoreCase)
        && (Without is null || !userAgent.Contains(Without, StringComparison.OrdinalIgnoreCase))
        && (Also is null || userAgent.Contains(Also, StringComparison.OrdinalIgnoreCase));
}
