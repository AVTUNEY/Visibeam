using Visibeam.Analytics.Recording;
using Visibeam.Analytics.Sessions;
using Visibeam.Conformance.Comparing;
using Visibeam.Conformance.Scenarios;
using Visibeam.Domain.Recording;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;
using Visibeam.Testing;

namespace Visibeam.Conformance.Products;

internal sealed class VisibeamRecording(TenantSession session, ReportScope scope, CancellationToken cancellationToken)
{
    private const int MostRows = 100;
    private const int StepSize = 10;

    private readonly EventFacts _facts = new();

    public static async Task SendAsync(RecordingBuilder builder, TestTenant tenant, Guid eventId, TrafficEvent item, CaseRecording recording)
    {
        var view = new EventBuilder(tenant).View(0) with { Id = eventId, OccurredAt = item.At };
        await builder.SwitchOnAsync();
        if (recording.Seconds > 0)
        {
            await builder.ReplayAsync(view, recording.Seconds);
        }

        foreach (var depth in recording.Depths)
        {
            await builder.AddAsync(view, RecordingBuilder.Scroll(view, depth));
        }

        if (recording.Clicks.Count > 0)
        {
            await builder.AddAsync(view, [.. recording.Points.Select((point, index) => RecordingBuilder.Click(view, index + 1, point.X, point.Y))]);
        }
    }

    public async Task<EventFacts> ReadAsync(string? find)
    {
        foreach (var page in (await PagesAsync(InteractionKind.Click)).Rows)
        {
            _facts.Add($"heat.clicks[{page.Path}]", page.Count);
            _facts.Add($"heat.clickingVisits[{page.Path}]", page.Visits);
            var heat = await ClickHeatQuery.RunAsync(session, scope, page.Path, WidthClass.Wide, cancellationToken);
            foreach (var spot in heat.Spots)
            {
                var (x, y) = (spot.Column * CaseRecording.PageWidth / ClickHeat.Columns, spot.Row * CaseRecording.PageHeight / ClickHeat.Rows);
                _facts.Add($"heat.spot[{page.Path}, {x}, {y}]", spot.Clicks);
            }
        }

        foreach (var page in (await PagesAsync(InteractionKind.Scroll)).Rows)
        {
            _facts.Add($"heat.scrollingVisits[{page.Path}]", page.Visits);
            await AddDepthsAsync(page.Path);
        }

        foreach (var least in RecordingFacts.LeastLengths)
        {
            var search = new RecordingSearch { LeastSeconds = least, Text = find, Visitor = find is null ? null : new SessionSearch(find, [], []) };
            var list = await RecordingListQuery.RunAsync(session, scope, search, new(1, MostRows), cancellationToken);
            RecordingFacts.Add(_facts, least, list.Rows.Select(static row => row.Seconds));
        }

        return _facts;
    }

    private Task<HeatPageList> PagesAsync(InteractionKind kind) =>
        HeatPagesQuery.RunAsync(session, scope, kind, null, new(1, MostRows), cancellationToken);

    private async Task AddDepthsAsync(string path)
    {
        var heat = await ScrollHeatQuery.RunAsync(session, scope, path, WidthClass.Wide, cancellationToken);
        var reached = new[] { heat.Visits }.Concat(heat.Steps.Select(static step => step.Visits)).Append(0).ToArray();
        for (var step = 0; step < reached.Length - 1; step++)
        {
            _facts.Add($"heat.depth[{path}, {step * StepSize}]", reached[step] - reached[step + 1]);
        }
    }
}
