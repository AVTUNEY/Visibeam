using Visibeam.Domain.Events;

namespace Visibeam.Analytics.Querying;

internal static class ReferrerBrandSql
{
    private const char OpenEnd = '.';

    public static string Expression(string domain) =>
        $"(case when coalesce({domain}, '') = '' then '' {string.Join(' ', ReferrerBrands.All.Select(brand => Branch(brand, domain)))} else {domain} end)";

    private static string Branch(ReferrerBrand brand, string domain) =>
        $"when {string.Join(" or ", brand.Domains.Select(known => Condition(known, domain)))} then '{brand.Name}'";

    private static string Condition(string known, string domain) => known[^1] == OpenEnd
        ? $"{domain} like '{known}%' or {domain} like '%.{known}%'"
        : $"{domain} = '{known}' or {domain} like '%.{known}'";
}
