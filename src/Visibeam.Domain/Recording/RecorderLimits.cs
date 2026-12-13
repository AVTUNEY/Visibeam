namespace Visibeam.Domain.Recording;

public static class RecorderLimits
{
    public const int LeastRate = 1;
    public const int MostRate = 100;
    public const int ShortestRecording = 30;
    public const int LongestRecording = 3_600;
    public const int MostDays = 365;
    public const int LongestSelector = 500;
    public const int LongestName = 100;
    public const int LongestElement = 200;
    public const int MostInteractionsPerView = 500;
    public const int DeepestPage = 200_000;
}
