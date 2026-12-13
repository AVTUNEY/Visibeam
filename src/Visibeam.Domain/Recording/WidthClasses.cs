namespace Visibeam.Domain.Recording;

public static class WidthClasses
{
    private const int FirstMedium = 600;
    private const int FirstWide = 1024;

    public static IReadOnlyList<WidthClass> All { get; } = Enum.GetValues<WidthClass>();

    public static WidthClass Of(int viewportWidth) => viewportWidth switch
    {
        < FirstMedium => WidthClass.Narrow,
        < FirstWide => WidthClass.Medium,
        _ => WidthClass.Wide,
    };
}
