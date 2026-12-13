using System.Globalization;
using Microsoft.Extensions.Primitives;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Api.Configuration;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Api.Reports;

internal static class ReportRules
{
    public static IReadOnlyDictionary<string, IReadOnlyList<string>> Codes { get; } = new Dictionary<string, IReadOnlyList<string>>
    {
        ["compare"] = ReportAddress.ComparisonCodes,
        ["match"] = ["all", "any"],
        ["bounces"] = ["shown", "hidden"],
        ["order"] = ["asc", "desc"],
    };

    public static ApiProblem? Check(IReadOnlyDictionary<string, StringValues> query, ReportAddress address)
    {
        if (query.TryGetValue("range", out var range) && RangeSelection.Parse(range) is null)
        {
            return Invalid("problem.Range", range.ToString());
        }

        foreach (var (key, codes) in Codes)
        {
            if (query.TryGetValue(key, out var chosen) && !codes.Contains(chosen.ToString()))
            {
                return Invalid("problem.Choice", key, chosen.ToString(), string.Join(", ", codes));
            }
        }

        return Check(query, "f", address.Filters.Fields.Count, static code => FilterCode.Parse(code) is not null)
            ?? Check(query, "p", address.Filters.Properties.Count, static code => PropertyFilterCode.Parse(code) is not null);
    }

    public static ApiProblem Invalid(string text, params object[] values) =>
        ApiProblems.Invalid(ApiTexts.With(text, values));

    public static ApiProblem InvalidChoice(string key, string? chosen, IEnumerable<string> allowed) =>
        Invalid("problem.Choice", key, chosen ?? "", string.Join(", ", allowed));

    private static ApiProblem? Check(IReadOnlyDictionary<string, StringValues> query, string key, int read, Func<string?, bool> isValid)
    {
        var given = query.GetValueOrDefault(key);
        return given.Count == read
            ? null
            : given.FirstOrDefault(code => !isValid(code)) is { } wrong ? Invalid("problem.Filter", wrong) : Invalid("problem.TooManyFilters", read);
    }
}
