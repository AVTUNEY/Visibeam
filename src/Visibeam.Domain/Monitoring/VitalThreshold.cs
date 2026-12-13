namespace Visibeam.Domain.Monitoring;

public sealed record VitalThreshold(double Good, double Poor)
{
    private static readonly VitalThreshold _largestPaint = new(2_500, 4_000);
    private static readonly VitalThreshold _interaction = new(200, 500);
    private static readonly VitalThreshold _layoutShift = new(0.1, 0.25);
    private static readonly VitalThreshold _firstPaint = new(1_800, 3_000);
    private static readonly VitalThreshold _firstByte = new(800, 1_800);

    public static VitalThreshold Of(WebVital vital) => vital switch
    {
        WebVital.Lcp => _largestPaint,
        WebVital.Inp => _interaction,
        WebVital.Cls => _layoutShift,
        WebVital.Fcp => _firstPaint,
        WebVital.Ttfb => _firstByte,
        _ => throw new ArgumentOutOfRangeException(nameof(vital), vital, "The vital has no threshold."),
    };

    public VitalGrade Grade(double value) => value <= Good ? VitalGrade.Good : value <= Poor ? VitalGrade.Fair : VitalGrade.Poor;
}
