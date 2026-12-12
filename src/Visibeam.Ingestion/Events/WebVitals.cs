namespace Visibeam.Ingestion.Events;

public sealed record WebVitals(double? Lcp, double? Inp, double? Cls, double? Fcp, double? Ttfb)
{
    public bool IsEmpty => Lcp is null && Inp is null && Cls is null && Fcp is null && Ttfb is null;
}
