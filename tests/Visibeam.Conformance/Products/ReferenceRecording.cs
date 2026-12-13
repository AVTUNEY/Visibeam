using System.Net.Http.Json;
using System.Text.Json;
using Visibeam.Conformance.Comparing;
using Visibeam.Conformance.Scenarios;

namespace Visibeam.Conformance.Products;

internal sealed class ReferenceRecording(HttpClient http, string id)
{
    private const string MasksEverything = "strict";

    private bool _isOn;

    public async Task SendAsync(TrafficEvent item, CaseRecording recording, string token, CancellationToken cancellationToken)
    {
        if (!_isOn)
        {
            var settings = new { replayConfig = new { replayEnabled = true, heatmapEnabled = true, sampleRate = 1, heatmapSampleRate = 1, maskLevel = MasksEverything, maxDuration = 600_000 } };
            using var changed = await http.PostAsJsonAsync($"/api/websites/{id}", settings, cancellationToken);
            changed.EnsureSuccessStatusCode();
            _isOn = true;
        }

        var start = item.At.ToUnixTimeMilliseconds();
        var page = new { pageW = CaseRecording.PageWidth, pageH = CaseRecording.PageHeight, viewportW = CaseRecording.PageWidth, viewportH = CaseRecording.ViewportHeight };
        object[] interactions =
        [
            .. recording.Points.Select((point, index) => new
            {
                type = "click", url = item.Url, x = point.X, y = point.Y, pageX = point.X, pageY = point.Y, page.pageW, page.pageH, page.viewportW, page.viewportH, timestamp = start + index + 1,
            }),
            .. recording.Depths.Select(depth => new
            {
                type = "scroll", url = item.Url, scrollPct = depth, page.pageW, page.pageH, page.viewportW, page.viewportH, timestamp = start + 1,
            }),
        ];
        if (interactions.Length > 0)
        {
            await PostAsync("heatmap", interactions, item, token, cancellationToken);
        }

        if (recording.Seconds > 0)
        {
            object[] moments = [new { type = 4, timestamp = start, data = new { } }, new { type = 2, timestamp = start + (recording.Seconds * 1000L), data = new { } }];
            await PostAsync("record", moments, item, token, cancellationToken);
        }
    }

    public static async Task<EventFacts> ReadAsync(Func<string, Task<JsonElement>> get, string query)
    {
        var facts = new EventFacts();
        var clicks = await get($"heatmaps?{query}&mode=click");
        foreach (var page in clicks.GetProperty("pages").EnumerateArray())
        {
            var path = page.GetProperty("urlPath").GetString()!;
            facts.Add($"heat.clicks[{path}]", page.GetProperty("count").GetInt64());
            facts.Add($"heat.clickingVisits[{path}]", page.GetProperty("sessions").GetInt64());
            foreach (var point in (await get($"heatmaps?{query}&mode=click&urlPath={Uri.EscapeDataString(path)}")).GetProperty("points").EnumerateArray())
            {
                facts.Add($"heat.spot[{path}, {point.GetProperty("pageX").GetInt32()}, {point.GetProperty("pageY").GetInt32()}]", point.GetProperty("count").GetInt64());
            }
        }

        foreach (var page in (await get($"heatmaps?{query}&mode=scroll")).GetProperty("pages").EnumerateArray())
        {
            var path = page.GetProperty("urlPath").GetString()!;
            facts.Add($"heat.scrollingVisits[{path}]", page.GetProperty("sessions").GetInt64());
            var scroll = (await get($"heatmaps?{query}&mode=scroll&urlPath={Uri.EscapeDataString(path)}")).GetProperty("scroll");
            foreach (var bucket in scroll.GetProperty("buckets").EnumerateArray())
            {
                facts.Add($"heat.depth[{path}, {bucket.GetProperty("depth").GetInt32()}]", bucket.GetProperty("sessions").GetInt64());
            }
        }

        return facts;
    }

    public static async Task AddReplaysAsync(EventFacts facts, Func<string, Task<JsonElement>> get, string query, string? find)
    {
        var search = find is null ? "" : $"&search={Uri.EscapeDataString(find)}";
        foreach (var least in RecordingFacts.LeastLengths)
        {
            var replays = await get($"replays?{query}{search}&minDuration={least}&pageSize=100");
            RecordingFacts.Add(facts, least, replays.GetProperty("data").EnumerateArray().Select(static row => Number(row, "duration") / 1000));
        }
    }

    private static long Number(JsonElement row, string name) =>
        row.GetProperty(name) is { ValueKind: JsonValueKind.String } text ? long.Parse(text.GetString()!, System.Globalization.CultureInfo.InvariantCulture) : row.GetProperty(name).GetInt64();

    private async Task PostAsync(string type, object[] events, TrafficEvent item, string token, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/record")
        {
            Content = JsonContent.Create(new { type, payload = new { website = id, events, timestamp = item.At.ToUnixTimeSeconds() } }),
        };
        request.Headers.Add(ReferenceSecrets.CacheHeader, token);
        request.Headers.Add("User-Agent", Testing.CollectorHost.BrowserAgent);
        using var response = await http.SendAsync(request, cancellationToken);
        var answer = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!answer.Contains("\"ok\":true", StringComparison.Ordinal))
        {
            throw new HttpRequestException($"{(int)response.StatusCode} for a recording: {answer}");
        }
    }
}
