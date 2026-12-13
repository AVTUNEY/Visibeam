using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Visibeam.Client;

public sealed class VisibeamCollector(HttpClient http, CollectorOptions options)
{
    public const int LargestBatch = 500;
    private readonly Uri _address = new(options.Address, options.Path);
    private readonly RetryRules _retries = new(options.MostAttempts, options.LongestWait, options.Clock);

    public Task<CollectResult> SendAsync(ServerEvent item, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(item);
        return PostAsync(
            _address, item with { Site = options.Site }, CollectorJsonContext.Default.ServerEvent, CollectorJsonContext.Default.CollectResult, cancellationToken);
    }

    public async Task<BatchResult> SendAsync(IReadOnlyList<ServerEvent> items, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(items);
        var (accepted, problems, start) = (0, new List<BatchProblem>(), 0);
        foreach (var part in items.Select(item => item with { Site = options.Site }).Chunk(LargestBatch))
        {
            var result = await PostAsync(
                new($"{_address.AbsoluteUri}/batch"), part, CollectorJsonContext.Default.ServerEventArray, CollectorJsonContext.Default.BatchResult, cancellationToken).ConfigureAwait(false);
            accepted += result.Accepted;
            problems.AddRange(result.Problems.Select(problem => problem with { Index = problem.Index + start }));
            start += part.Length;
        }

        return new(items.Count, accepted, problems);
    }

    private async Task<TAnswer> PostAsync<T, TAnswer>(
        Uri address, T value, JsonTypeInfo<T> type, JsonTypeInfo<TAnswer> answerType, CancellationToken cancellationToken)
    {
        using var answer = await _retries.SendAsync(
            http, () => new(HttpMethod.Post, address) { Content = JsonContent.Create(value, type) }, isRepeatable: true, cancellationToken).ConfigureAwait(false);
        if (!answer.IsSuccessStatusCode)
        {
            throw await FailAsync(answer, cancellationToken).ConfigureAwait(false);
        }

        return await answer.Content.ReadFromJsonAsync(answerType, cancellationToken).ConfigureAwait(false)
            ?? throw new VisibeamException(HttpStatusCode.OK, "The answer is empty.");
    }

    private static async Task<VisibeamException> FailAsync(HttpResponseMessage answer, CancellationToken cancellationToken)
    {
        try
        {
            var refused = await answer.Content.ReadFromJsonAsync(CollectorJsonContext.Default.CollectResult, cancellationToken).ConfigureAwait(false);
            return new(answer.StatusCode, refused?.Message ?? answer.StatusCode.ToString(), refused?.Code);
        }
        catch (JsonException)
        {
            return new(answer.StatusCode, $"The collector answered {(int)answer.StatusCode}.");
        }
    }
}
