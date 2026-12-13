using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Visibeam.Ingestion.Payloads;

namespace Visibeam.Collector.Collecting;

internal static class CollectEndpoints
{
    private const int SingleBodyLimit = 256 * 1024;
    private const int BatchBodyLimit = 8 * 1024 * 1024;
    private const int LargestBatch = 500;
    private const string RetryAfterSeconds = "5";
    private const string NextMinuteSeconds = "60";

    public static void MapCollection(this IEndpointRouteBuilder routes, string path)
    {
        routes.MapPost(path, CollectOneAsync).WithMetadata(new RequestBodyLimit(SingleBodyLimit));
        routes.MapPost($"{path}/batch", CollectManyAsync).WithMetadata(new RequestBodyLimit(BatchBodyLimit));
    }

    public static Task WriteAsync(HttpContext context, CollectResult result) =>
        WriteAsync(context, result.StatusCode, result.Response, CollectorResponseContext.Default.CollectResponse);

    private static async Task CollectOneAsync(HttpContext context, EventCollector collector, ClientRequest client)
    {
        var payload = await ReadAsync(context, CollectorJsonContext.Default.EventPayload);
        var result = payload is null
            ? new(StatusCodes.Status400BadRequest, CollectResponse.Unreadable)
            : await collector.CollectAsync(payload, client.Origin(context), context.RequestAborted);
        await WriteAsync(context, result);
    }

    private static async Task CollectManyAsync(HttpContext context, EventCollector collector, ClientRequest client)
    {
        var payloads = await ReadAsync(context, CollectorJsonContext.Default.EventPayloadArray);
        if (payloads is null || payloads.Length > LargestBatch)
        {
            var refusal = payloads is null ? CollectResponse.Unreadable : CollectResponse.TooMany;
            await WriteAsync(context, StatusCodes.Status400BadRequest, refusal, CollectorResponseContext.Default.CollectResponse);
            return;
        }

        var origin = client.Origin(context);
        var results = await Task.WhenAll(payloads.Select(payload => payload is null
            ? Task.FromResult(new CollectResult(StatusCodes.Status400BadRequest, CollectResponse.Unreadable))
            : collector.CollectAsync(payload, origin, context.RequestAborted)));
        BatchItemProblem[] problems =
        [
            .. results.Select(static (result, index) => new BatchItemProblem(index, result.StatusCode, result.Response))
                .Where(static item => item.StatusCode != StatusCodes.Status200OK),
        ];
        var response = new BatchResponse(payloads.Length, payloads.Length - problems.Length, problems);
        await WriteAsync(context, StatusCodes.Status200OK, response, CollectorResponseContext.Default.BatchResponse);
    }

    private static async Task<T?> ReadAsync<T>(HttpContext context, JsonTypeInfo<T> type)
        where T : class
    {
        try
        {
            return await JsonSerializer.DeserializeAsync(context.Request.Body, type, context.RequestAborted);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static Task WriteAsync<T>(HttpContext context, int statusCode, T response, JsonTypeInfo<T> type)
    {
        context.Response.StatusCode = statusCode;
        if (statusCode is StatusCodes.Status503ServiceUnavailable or StatusCodes.Status429TooManyRequests)
        {
            context.Response.Headers.RetryAfter = statusCode == StatusCodes.Status429TooManyRequests ? NextMinuteSeconds : RetryAfterSeconds;
        }

        return context.Response.WriteAsJsonAsync(response, type, cancellationToken: context.RequestAborted);
    }
}
