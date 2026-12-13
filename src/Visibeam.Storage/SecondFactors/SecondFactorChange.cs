namespace Visibeam.Storage.SecondFactors;

public sealed record SecondFactorChange(SecondFactorProblem Problem, IReadOnlyList<string> Codes, string? SessionToken = null);
