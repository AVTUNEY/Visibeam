using System.IO.Compression;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Visibeam.Domain.Recording;
using Visibeam.Ingestion.Events;
using Visibeam.Ingestion.Recording;
using Visibeam.Storage;

namespace Visibeam.Testing;

public sealed class RecordingBuilder(TestDatabase database, TestTenant tenant, RecordingOptions? options = null)
{
    private const int LongestSeconds = 600;

    public async Task FillAsync(CollectedEvent view)
    {
        await SwitchOnAsync();
        await StoreAsync(view);
        await ReplayAsync(view, 30);
        await AddAsync(view, Scroll(view, 60), Click(view, 1, 10, 20));
        await KeepPageAsync(view);
    }

    public Task SwitchOnAsync(int keepDays = 30) => database.ExecuteAsync(
        $"""
        insert into site_recorders (site_id, workspace_id, replay, heatmap, replay_rate, heatmap_rate, masking, longest_seconds, left_out, keep_days, changed_at)
        values ('{tenant.SiteId}', '{tenant.Access.WorkspaceId}', true, true, 100, 100, 1, {LongestSeconds}, '', {keepDays}, now())
        on conflict (site_id) do update set keep_days = excluded.keep_days
        """);

    public Task StoreAsync(params CollectedEvent[] events) => UseAsync<IEventStore, int>(events[0], async store =>
    {
        await store.WriteAsync(events, CancellationToken.None);
        return events.Length;
    });

    public Task<RecordingAnswer> ReplayAsync(CollectedEvent view, int seconds, int number = 0, int from = 0, string content = "[]") =>
        UseAsync<IRecordingStore, RecordingAnswer>(view, store => store.AppendAsync(
            new(Pass(view), number, view.OccurredAt.AddSeconds(from), view.OccurredAt.AddSeconds(seconds), 2, Pack(content), LongestSeconds), CancellationToken.None));

    public Task<RecordingAnswer> AddAsync(CollectedEvent view, params RecordedInteraction[] interactions) =>
        UseAsync<IRecordingStore, RecordingAnswer>(view, store => store.AddAsync(Pass(view), interactions, CancellationToken.None));

    public Task<RecordingAnswer> KeepPageAsync(CollectedEvent view, string content = "[]", int width = 1200) =>
        UseAsync<IRecordingStore, RecordingAnswer>(view, store => store.KeepPageAsync(new(Pass(view), width, width, 3000, Pack(content)), CancellationToken.None));

    public static RecordedInteraction Click(CollectedEvent view, int number, int x, int y, string element = "button.buy", int width = 1200) =>
        new(number, InteractionKind.Click, view.OccurredAt.AddSeconds(number), width, width, 3000, x, y, null, element);

    public static RecordedInteraction Scroll(CollectedEvent view, int depth, int width = 1200) =>
        new(0, InteractionKind.Scroll, view.OccurredAt.AddSeconds(1), width, width, 3000, null, null, depth, null);

    public static RecorderPass Pass(CollectedEvent view) => new(view.SiteId, view.Id, view.OccurredAt, true, true);

    private static byte[] Pack(string content)
    {
        using var packed = new MemoryStream();
        using (var target = new GZipStream(packed, CompressionLevel.Fastest))
        {
            target.Write(Encoding.UTF8.GetBytes(content));
        }

        return packed.ToArray();
    }

    private async Task<TResult> UseAsync<TService, TResult>(CollectedEvent view, Func<TService, Task<TResult>> use)
        where TService : notnull
    {
        await using var services = new ServiceCollection()
            .AddLogging()
            .AddSingleton<TimeProvider>(new FakeTimeProvider(view.OccurredAt.AddMinutes(1)))
            .AddSingleton(options ?? new())
            .AddCollectorStorage(database.Options)
            .BuildServiceProvider();
        return await use(services.GetRequiredService<TService>());
    }
}
