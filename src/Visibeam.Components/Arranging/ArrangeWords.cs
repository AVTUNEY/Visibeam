using System.Globalization;

namespace Visibeam.Components.Arranging;

public sealed record ArrangeWords(string Grip, string Help, string Taken, string Moved, string Placed, string Returned)
{
    public static ArrangeWords None { get; } = new("", "", "", "", "", "");

    internal static string Say(string words, string name, int position, int count) => string.Format(CultureInfo.CurrentCulture, words, name, position, count);
}
