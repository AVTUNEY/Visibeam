namespace Visibeam.Ingestion.Enrichment;

internal sealed class DomainList(params string[] domains)
{
    public bool Contains(string? hostname)
    {
        if (hostname is null)
        {
            return false;
        }

        foreach (var domain in domains)
        {
            if (IsDomainOrSubdomain(hostname, domain))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsDomainOrSubdomain(string hostname, string domain)
    {
        var anyTopLevel = domain[^1] == '.';
        var start = anyTopLevel
            ? hostname.IndexOf(domain, StringComparison.OrdinalIgnoreCase)
            : hostname.EndsWith(domain, StringComparison.OrdinalIgnoreCase) ? hostname.Length - domain.Length : -1;
        return start == 0 || (start > 0 && hostname[start - 1] == '.');
    }
}
