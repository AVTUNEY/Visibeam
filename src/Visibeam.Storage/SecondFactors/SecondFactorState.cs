namespace Visibeam.Storage.SecondFactors;

public sealed record SecondFactorState(bool IsOn, bool IsRequired, int CodesLeft, DateTimeOffset? Since);
