using System.Security.Cryptography;
using System.Text;
using Npgsql;
using Visibeam.Ingestion;
using Visibeam.Ingestion.Enrichment;
using Visibeam.Ingestion.Events;
using Visibeam.Ingestion.Identity;
using Visibeam.Ingestion.Payloads;

namespace Visibeam.DataSeeder.Demo;

internal sealed class DemoSeeder(IEventStore store, NpgsqlDataSource collector, TimeProvider clock, TextWriter output)
{
    private const int BatchSize = 1_000;
    private const string IdentitySecret = "visibeam demo data";

    public async Task<bool> RunAsync(IReadOnlyList<DemoTarget> targets, DemoOptions options, CancellationToken cancellationToken)
    {
        await using var connection = await collector.OpenConnectionAsync(cancellationToken);
        foreach (var target in targets)
        {
            if (!await TryReserveAsync(connection, target, cancellationToken))
            {
                await output.WriteLineAsync($"{target.Site.Name} ({target.SiteId}) already has events or is being filled. Nothing was written.");
                return false;
            }
        }

        var startedAt = clock.GetTimestamp();
        var counts = await Task.WhenAll(targets.Select(target => Task.Run(() => FillAsync(target, options, cancellationToken), cancellationToken)));
        await output.WriteLineAsync($"{counts.Sum():N0} events in {clock.GetElapsedTime(startedAt).TotalSeconds:F0} s");
        return true;
    }

    private async Task<int> FillAsync(DemoTarget target, DemoOptions options, CancellationToken cancellationToken)
    {
        var first = DateOnly.FromDateTime(options.Until.UtcDateTime).AddMonths(-options.Months);
        var days = DateOnly.FromDateTime(options.Until.UtcDateTime.AddTicks(-1)).DayNumber - first.DayNumber;
        var traffic = new DemoTraffic(target, Factory(), options.Seed, options.Until, days);
        var written = 0;
        for (var day = first; day <= traffic.LastDay; day = day.AddDays(1))
        {
            foreach (var chunk in traffic.EventsOf(day).Chunk(BatchSize))
            {
                await store.WriteAsync(chunk, cancellationToken);
                written += chunk.Length;
            }
        }

        await output.WriteLineAsync($"{target.Site.Name}: {written:N0} events since {first:yyyy-MM-dd}");
        return written;
    }

    private static async Task<bool> TryReserveAsync(NpgsqlConnection connection, DemoTarget target, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            "select pg_try_advisory_lock(hashtextextended($1::text, 0)) and not exists (select from events where site_id = $1)", connection)
        {
            Parameters = { new() { Value = target.SiteId } },
        };
        return (bool)(await command.ExecuteScalarAsync(cancellationToken))!;
    }

    private EventFactory Factory() => new(
        new CollectionOptions { AcceptServerSideFields = true },
        new SessionKeyFactory(SHA256.HashData(Encoding.UTF8.GetBytes(IdentitySecret)), SaltRotation.Monthly, allowClientSalt: false),
        new UnknownPlace(),
        new NetworkList([]),
        clock);
}
