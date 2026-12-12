namespace Visibeam.Components.Figures;

internal static class FigureParts
{
    public static IEnumerable<(string Text, bool IsUnit)> Split(string figure)
    {
        var start = 0;
        for (var index = 1; index <= figure.Length; index++)
        {
            if (index == figure.Length || IsUnit(figure, index) != IsUnit(figure, start))
            {
                yield return (figure[start..index], IsUnit(figure, start));
                start = index;
            }
        }
    }

    private static bool IsUnit(string figure, int index) =>
        char.IsLetter(figure[index]) || (figure[index] == '.' && index > 0 && char.IsLetter(figure[index - 1]));
}
