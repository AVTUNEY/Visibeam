namespace Visibeam.Client;

public sealed record BatchProblem(int Index, int StatusCode, CollectResult Response);
