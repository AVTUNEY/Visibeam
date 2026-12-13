namespace Visibeam.Domain.Monitoring;

public static class ErrorLengths
{
    public const int Name = 200;
    public const int Message = 2_000;
    public const int Stack = 16_000;
    public const int File = 500;
    public const int Function = 200;
    public const int Frames = 50;
    public const int Release = 100;
    public const int Environment = 50;
    public const int Tags = 20;
    public const int TagKey = 50;
    public const int TagValue = 200;
    public const int FingerprintParts = 5;
    public const int FingerprintPart = 200;
}
