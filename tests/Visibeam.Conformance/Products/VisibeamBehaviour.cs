using Visibeam.Analytics.Conversions;
using Visibeam.Analytics.Funnels;
using Visibeam.Analytics.Goals;
using Visibeam.Analytics.Journeys;
using Visibeam.Analytics.Retention;
using Visibeam.Conformance.Comparing;
using Visibeam.Conformance.Scenarios;
using Visibeam.Domain.Behaviour;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Conformance.Products;

internal sealed class VisibeamBehaviour(TenantSession session, ReportScope scope, BucketUnit unit, BucketLabels labels, CancellationToken cancellationToken)
{
    private readonly BehaviourFacts _facts = new();

    public async Task<BehaviourFacts> ReadAsync(BehaviourRequest request)
    {
        if (request.Goal is { } goal)
        {
            await AddGoalAsync(goal, request.By);
        }

        if (request.Funnel is { } funnel)
        {
            await AddFunnelAsync(funnel, request.By);
        }

        if (request.Journey is { } journey)
        {
            foreach (var path in (await JourneyQuery.RunAsync(session, scope, journey, cancellationToken)).Common)
            {
                _facts.AddPath(path.Steps.Select(static step => step.Name), path.Visits);
            }
        }

        if (request.WantsRetention)
        {
            foreach (var day in await RetentionQuery.RunAsync(session, scope, cancellationToken))
            {
                foreach (var (later, visitors) in day.Returned)
                {
                    _facts.AddReturn(day.Day, later, day.Visitors, visitors);
                }
            }
        }

        return _facts;
    }

    private async Task AddGoalAsync(ReportStep goal, FilterField? by)
    {
        var result = await GoalQuery.RunAsync(session, scope, goal, cancellationToken);
        _facts.AddGoal(result.Visitors, result.Converted, result.Completions, result.MedianSeconds);
        AddSeries("goal", await GoalQuery.SeriesAsync(session, scope, goal, unit, cancellationToken));
        if (by is { } field)
        {
            foreach (var row in await GoalQuery.BreakdownAsync(session, scope, goal, field, cancellationToken))
            {
                _facts.Add($"goal.by[{row.Value}]", $"{row.Converted} of {row.Visitors}");
            }
        }
    }

    private async Task AddFunnelAsync(SavedReportDefinition funnel, FilterField? by)
    {
        var result = await FunnelQuery.RunAsync(session, scope, funnel, cancellationToken);
        foreach (var (index, step) in result.Steps.Index())
        {
            _facts.AddStep(index + 1, step.Visitors, step.MedianSeconds);
        }

        _facts.AddSeconds("funnel.median", result.MedianSeconds);
        AddSeries("funnel", await FunnelQuery.SeriesAsync(session, scope, funnel, unit, cancellationToken));
        if (by is { } field)
        {
            foreach (var row in await FunnelQuery.BreakdownAsync(session, scope, funnel, field, cancellationToken))
            {
                _facts.Add($"funnel.by[{row.Value}]", string.Join(' ', row.Visitors));
            }
        }
    }

    private void AddSeries(string report, IReadOnlyList<ConversionPoint> points)
    {
        foreach (var (label, point) in labels.FromInstants(points.Select(static point => point.At), scope.TimeZone, unit).Zip(points))
        {
            _facts.AddBucket(report, label, point.Entered, point.Converted);
        }
    }
}
