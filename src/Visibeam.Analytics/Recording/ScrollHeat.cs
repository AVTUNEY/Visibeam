namespace Visibeam.Analytics.Recording;

public sealed record ScrollHeat(long Visits, double? TypicalDepth, IReadOnlyList<ScrollStep> Steps);
