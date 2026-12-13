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
    private readonly Lock _counting = new();

    private long? _pendingBytes;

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

    public (int Files, long Bytes) Pending()
    {
        var files = PendingFiles();
        return (files.Length, files.Sum(Length));
    }

    public int CountSetAside() => Count(_rejected) + Count(_expired);

    public async Task<bool> TryAppendAsync(IReadOnlyList<CollectedEvent> events)
    {
        try
        {
            if (CountBytes(0) >= options.MaxSpoolBytes)
            {
                SpoolFull(options.MaxSpoolBytes);
                return false;
            }

            CountBytes(await WriteFileAsync(_pending, $"{Guid.CreateVersion7(clock.GetUtcNow()):N}.jsonl", events));
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            SpoolFailed(exception);
            return false;
        }
    }

    public async Task<bool> TryKeepRejectedAsync(CollectedEvent collected)
    {
        try
        {
            await WriteFileAsync(_rejected, $"{collected.SiteId:N}-{collected.Id:N}.jsonl", [collected]);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            SpoolFailed(exception);
            return false;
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

    public void Remove(string file)
    {
        var length = new FileInfo(file).Length;
        File.Delete(file);
        CountBytes(-length);
    }

    public void SetAsideExpired(string file) => Move(file, _expired);

    public void SetAsideRejected(string file) => Move(file, _rejected);

    private void Move(string file, string directory)
    {
        var length = new FileInfo(file).Length;
        Directory.CreateDirectory(directory);
        File.Move(file, Path.Combine(directory, Path.GetFileName(file)), overwrite: true);
        CountBytes(-length);
    }

    private long CountBytes(long change)
    {
        lock (_counting)
        {
            _pendingBytes = _pendingBytes is { } known ? known + change : PendingFiles().Sum(Length);
            return _pendingBytes.Value;
        }
    }

    private static int Count(string directory) => Directory.Exists(directory) ? Directory.GetFiles(directory, FilePattern).Length : 0;

    private static long Length(string file)
    {
        var info = new FileInfo(file);
        try
        {
            return info.Length;
        }
        catch (FileNotFoundException)
        {
            return 0;
        }
    }

    private static async Task<long> WriteFileAsync(string directory, string name, IReadOnlyList<CollectedEvent> events)
    {
        Directory.CreateDirectory(directory);
        var target = Path.Combine(directory, name);
        var unfinished = target + UnfinishedSuffix;
        long length;
        await using (var stream = new FileStream(unfinished, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            foreach (var collected in events)
            {
                await JsonSerializer.SerializeAsync(stream, collected, CollectorJsonContext.Default.CollectedEvent);
                await stream.WriteAsync(_newLine);
            }

            stream.Flush(flushToDisk: true);
            length = stream.Length;
        }

        File.Move(unfinished, target, overwrite: true);
        return length;
    }

    [LoggerMessage(1101, LogLevel.Critical, "The spool has reached its limit of {Limit} bytes. Events are refused.")]
    private partial void SpoolFull(long limit);

    [LoggerMessage(1102, LogLevel.Critical, "The spool cannot be written. Events are refused.")]
    private partial void SpoolFailed(Exception exception);
}
