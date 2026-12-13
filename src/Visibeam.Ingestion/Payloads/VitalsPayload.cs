namespace Visibeam.Ingestion.Payloads;

public sealed record VitalsPayload(double? Lcp, double? Inp, double? Cls, double? Fcp, double? Ttfb, double? Age);
