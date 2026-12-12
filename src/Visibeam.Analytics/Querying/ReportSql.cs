using Npgsql;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Querying;

internal sealed class ReportSql
{
    public const short CustomEvent = (short)Domain.Events.EventKind.Custom;

    private readonly List<NpgsqlParameter> _parameters = [];

    private ReportSql(ReportScope scope)
    {
        Site = Add(scope.SiteId);
        From = Add(scope.Range.From.UtcDateTime);
        Until = Add(scope.Range.Until.UtcDateTime);
        Filters = FilterSql.Build(scope.Filters, this);
    }

    public string Site { get; }

    public string From { get; }

    public string Until { get; }

    public string Filters { get; }

    public string InRange => $"events.site_id = {Site} and events.occurred_at >= {From} and events.occurred_at < {Until}";

    public string Matching => $"{InRange}{Filters}";

    public static ReportSql For(ReportScope scope) => new(scope);

    public string Add(object value)
    {
        _parameters.Add(new() { Value = value });
        return $"${_parameters.Count}";
    }

    public NpgsqlCommand Command(TenantSession session, string sql)
    {
        var command = session.Command(sql);
        command.Parameters.AddRange(_parameters.ToArray());
        return command;
    }
}
