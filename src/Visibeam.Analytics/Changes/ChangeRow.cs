using Visibeam.Analytics.Headline;
using Visibeam.Analytics.Values;

namespace Visibeam.Analytics.Changes;

public sealed record ChangeRow(ValueKey Key, HeadlineResult Now, HeadlineResult Before);
