using Visibeam.Collector.Collecting;
using Visibeam.Ingestion.Recording;

namespace Visibeam.Collector.Recording;

internal static class RecordingEndpoints
{
    private const int LargestHeader = 4 * 1024;
    private const int LargestInteractions = 64 * 1024;

    public static void MapRecording(this IEndpointRouteBuilder routes, string path, RecordingOptions options)
    {
        var contentLimit = new RequestBodyLimit(options.LargestChunkBytes + LargestHeader);
        routes.MapPost($"{path}/replay", static (HttpContext context, RecordingCollector collector) => RunAsync(context, collector.AppendAsync))
            .WithMetadata(contentLimit);
        routes.MapPost($"{path}/page", static (HttpContext context, RecordingCollector collector) => RunAsync(context, collector.KeepPageAsync))
            .WithMetadata(contentLimit);
        routes.MapPost($"{path}/interactions", static (HttpContext context, RecordingCollector collector) => RunAsync(context, collector.AddAsync))
            .WithMetadata(new RequestBodyLimit(LargestInteractions));
    }

    private static async Task RunAsync(HttpContext context, Func<ReadOnlyMemory<byte>, CancellationToken, Task<CollectResult>> collect)
    {
        using var body = new MemoryStream();
        await context.Request.Body.CopyToAsync(body, context.RequestAborted);
        var result = await collect(body.GetBuffer().AsMemory(0, (int)body.Length), context.RequestAborted);
        await CollectEndpoints.WriteAsync(context, result);
    }
}
