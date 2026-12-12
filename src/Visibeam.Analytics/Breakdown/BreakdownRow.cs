using Visibeam.Analytics.Headline;
using Visibeam.Analytics.Values;

namespace Visibeam.Analytics.Breakdown;

public sealed record BreakdownRow(ValueKey Key, HeadlineResult Numbers);
