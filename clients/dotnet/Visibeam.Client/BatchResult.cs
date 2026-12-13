namespace Visibeam.Client;

public sealed record BatchResult(int Received, int Accepted, IReadOnlyList<BatchProblem> Problems);
