namespace Visibeam.Collector.Collecting;

internal sealed record BatchItemProblem(int Index, int StatusCode, CollectResponse Response);
