using Visibeam.Domain.Reporting;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Breakdown;

public static class BreakdownFields
{
    public const string Key = "by";
    public const int Most = 4;

    private const char Separator = '.';

    private static readonly FilterField[] _standard = [FilterField.Channel, FilterField.Device];

    public static IReadOnlyList<FilterField> Of(ReportAddress address)
    {
        FilterField[] chosen =
        [
            .. (address.Choice(Key) ?? "").Split(Separator, StringSplitOptions.RemoveEmptyEntries).Select(Parse).OfType<FilterField>().Where(address.Shows).Distinct().Take(Most),
        ];
        return chosen.Length == 0 ? _standard : chosen;
    }

    public static ReportAddress Choose(ReportAddress address, IReadOnlyList<FilterField> fields) =>
        address.Choose(Key, fields.SequenceEqual(_standard) ? null : string.Join(Separator, fields.Select(Code)));

    public static string Code(FilterField field) => field.ToString().ToLowerInvariant();

    public static FilterField? Parse(string? code)
    {
        FilterField[] known = [.. Enum.GetValues<FilterField>().Where(field => Code(field) == code)];
        return known.Length == 0 ? null : known[0];
    }
}
