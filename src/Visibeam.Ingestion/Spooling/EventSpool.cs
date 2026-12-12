using System.Text.Json;
using Microsoft.Extensions.Logging;
using Visibeam.Ingestion.Events;
using Visibeam.Ingestion.Payloads;

namespace Visibeam.Ingestion.Spooling;

internal sealed partial class EventSpool(CollectionOptions options, TimeProvider clock, ILogger<EventSpool> logger)
{
    private const string FilePattern = "*.jsonl";
    private const string UnfinishedSuffix = ".part";

    private static readonly byte[] _newLine = [(byte)'\n'];

    private readonly string _pending = Path.Combine(options.SpoolDirectory, "pending");
    private readonly string _rejected = Path.Combine(options.SpoolDirectory, "rejected");
    private readonly string _expired = Path.Combine(options.SpoolDirectory, "expired");

    public string[] PendingFiles()
    {
        if (!Directory.Exists(_pending))
        {
            return [];
        }

        var files = Directory.GetFiles(_pending, FilePattern);
        Array.Sort(files, StringComparer.Ordinal);
        return files;
    }

    public async Task<bool> TryAppendAsync(IReadOnlyList<CollectedEvent> events)
    {
        try
        {
            if (PendingBytes() >= options.MaxSpoolBytes)
            {
                SpoolFull(options.MaxSpoolBytes);
                return false;
            }

            await WriteFileAsync(_pending, events);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            SpoolFailed(exception);
            return false;
        }
    }

    public async Task TryKeepRejectedAsync(CollectedEvent collected)
    {
        try
        {
            await WriteFileAsync(_rejected, [collected]);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            SpoolFailed(exception);
        }
    }

    public static async Task<IReadOnlyList<CollectedEvent>> ReadAsync(string file, CancellationToken cancellationToken)
    {
        var events = new List<CollectedEvent>();
        await foreach (var line in File.ReadLinesAsync(file, cancellationToken))
        {
            if (JsonSerializer.Deserialize(line, CollectorJsonContext.Default.CollectedEvent) is { } collected)
            {
                events.Add(collected);
            }
        }

        return events;
    }

    public static void Remove(string file) => File.Delete(file);

    public void SetAsideExpired(string file) => Move(file, _expired);

    public void SetAsideRejected(string file) => Move(file, _rejected);

    private static void Move(string file, string directory)
    {
        Directory.CreateDirectory(directory);
        File.Move(file, Path.Combine(directory, Path.GetFileName(file)), overwrite: true);
    }

    private long PendingBytes() => PendingFiles().Sum(static file => new FileInfo(file).Length);

    private async Task WriteFileAsync(string directory, IReadOnlyList<CollectedEvent> events)
    {
        Directory.CreateDirectory(directory);
        var target = Path.Combine(directory, $"{Guid.CreateVersion7(clock.GetUtcNow()):N}.jsonl");
        var unfinished = target + UnfinishedSuffix;
        await using (var stream = new FileStream(unfinished, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            foreach (var collected in events)
            {
                await JsonSerializer.SerializeAsync(stream, collected, CollectorJsonContext.Default.CollectedEvent);
                await stream.WriteAsync(_newLine);
            }

            stream.Flush(flushToDisk: true);
        }

        File.Move(unfinished, target);
    }

    [LoggerMessage(1101, LogLevel.Critical, "The spool has reached its limit of {Limit} bytes. Events are refused.")]
    private partial void SpoolFull(long limit);

    [LoggerMessage(1102, LogLevel.Critical, "The spool cannot be written. Events are refused.")]
    private partial void SpoolFailed(Exception exception);
}
