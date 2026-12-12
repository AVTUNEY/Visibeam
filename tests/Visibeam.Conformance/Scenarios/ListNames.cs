using Visibeam.Analytics.Lists;

namespace Visibeam.Conformance.Scenarios;

internal static class ListNames
{
    public static string Of(ListKind kind) => char.ToLowerInvariant($"{kind}"[0]) + $"{kind}"[1..];
}
