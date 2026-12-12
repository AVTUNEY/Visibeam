namespace Visibeam.Collector.Collecting;

internal sealed record BatchResponse(int Received, int Accepted, IReadOnlyList<BatchItemProblem> Problems);
