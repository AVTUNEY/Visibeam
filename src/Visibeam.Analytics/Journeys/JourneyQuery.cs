using Npgsql;
using Visibeam.Analytics.Querying;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Journeys;

public static class JourneyQuery
{
    private const int PositionColumn = 1;
    private const int StepColumn = 2;
    private const int NextColumn = 3;
    private const int VisitsColumn = 4;
    private const int PathsColumn = 5;
    private const int StepsColumn = 6;

    public static async Task<JourneyResult> RunAsync(
        TenantSession session, ReportScope scope, JourneyRequest request, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        await using var command = sql.Command(session, JourneySql.Picture(JourneySql.Paths(request, sql)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var (visits, distinct) = (0L, 0L);
        List<JourneyPath> paths = [];
        List<JourneyNode> nodes = [];
        List<JourneyLink> links = [];
        while (await reader.ReadAsync(cancellationToken))
        {
            var count = reader.GetInt64(VisitsColumn);
            switch (reader.GetString(0))
            {
                case "path":
                    paths.Add(new([.. reader.GetFieldValue<string[]>(StepsColumn).Select(JourneyStep.Read)], count));
                    break;
                case "node":
                    nodes.Add(new(Place(reader, StepColumn, 0), count));
                    break;
                case "link":
                    links.Add(new(Place(reader, StepColumn, 0), Place(reader, NextColumn, 1), count));
                    break;
                default:
                    (visits, distinct) = (count, reader.GetInt64(PathsColumn));
                    break;
            }
        }

        return new(visits, distinct, paths, nodes, links);
    }

    private static JourneyPlace Place(NpgsqlDataReader reader, int column, int after) => new(
        (int)reader.GetInt64(PositionColumn) + after, reader.IsDBNull(column) ? null : JourneyStep.Read(reader.GetString(column)));
}
