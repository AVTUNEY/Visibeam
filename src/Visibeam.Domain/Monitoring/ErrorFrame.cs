namespace Visibeam.Domain.Monitoring;

public sealed record ErrorFrame(string File, string? Function, int Line, int Column);
