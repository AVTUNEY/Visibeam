namespace Visibeam.Ingestion.Enrichment;

internal sealed class ParameterList(params string[] parameters)
{
    public bool IsIn(string? query)
    {
        if (query is null)
        {
            return false;
        }

        foreach (var parameter in parameters)
        {
            if (StartsAParameter(query, parameter))
            {
                return true;
            }
        }

        return false;
    }

    private static bool StartsAParameter(string query, string parameter)
    {
        var index = query.IndexOf(parameter, StringComparison.OrdinalIgnoreCase);
        while (index > 0 && query[index - 1] != '&')
        {
            index = query.IndexOf(parameter, index + 1, StringComparison.OrdinalIgnoreCase);
        }

        return index >= 0;
    }
}
