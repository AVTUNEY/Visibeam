using Visibeam.Analytics.Querying;
using Visibeam.Domain.Events;

namespace Visibeam.Analytics.Properties;

internal sealed record ValueSql(string Expression, string Join)
{
    public static ValueSql For(PropertyKind kind, ReportSql sql) => kind switch
    {
        PropertyKind.Number => new("trim_scale(property.number_value)::text", ""),
        PropertyKind.Date => new($"to_char(property.date_value at time zone {sql.Zone}, 'YYYY-MM-DD')", ""),
        PropertyKind.List => new(
            "coalesce(item.value, '')",
            $"""

            cross join lateral jsonb_array_elements_text(
                case when property.kind = {(short)PropertyKind.List} then coalesce(property.text_value, '[]')::jsonb else '[]'::jsonb end) as item (value)
            """),
        _ => new("coalesce(property.text_value, '')", ""),
    };
}
