using Visibeam.Domain.Reporting;
using Visibeam.Web.Api.Reports;

namespace Visibeam.Web.Api.Configuration;

internal static class Filters
{
    private const int Most = 20;

    public static ApiProblem? Invalid(IReadOnlyList<string> fields, IReadOnlyList<string> properties)
    {
        var wrong = fields.FirstOrDefault(static code => FilterCode.Parse(code) is null) ?? properties.FirstOrDefault(static code => PropertyFilterCode.Parse(code) is null);
        return wrong is not null ? ReportRules.Invalid("problem.Filter", wrong)
            : fields.Count > Most || properties.Count > Most ? ReportRules.Invalid("problem.TooManyFilters", Most)
            : null;
    }
}
