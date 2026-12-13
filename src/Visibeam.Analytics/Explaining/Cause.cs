using Visibeam.Domain.Reporting;

namespace Visibeam.Analytics.Explaining;

public sealed record Cause(FilterField Field, string Value, long Now, long Before, double? Share)
{
    public long Difference => Now - Before;
}
