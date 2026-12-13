using Visibeam.Analytics.Revenue;

namespace Visibeam.Web.Api.Contracts;

internal sealed record RevenueAnswer(
    Period Period, Period? ComparedPeriod, IReadOnlyList<RevenueCurrency> Currencies, string? Currency, RevenueNumbers? Now, RevenueNumbers? Before);
