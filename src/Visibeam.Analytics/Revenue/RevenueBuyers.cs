namespace Visibeam.Analytics.Revenue;

public sealed record RevenueBuyers(IReadOnlyList<RevenueBuyer> Rows, long Total);
