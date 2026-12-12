using System.Buffers;
using System.Text;

namespace Visibeam.Ingestion.Enrichment;

internal static class BrokenEscapes
{
    private const int EscapeLength = 3;
    private const int LongestRune = 4;

    public static string DecodeAround(string value, bool plusIsSpace, SearchValues<byte> keptEscapes)
    {
        var text = new StringBuilder(value.Length);
        Span<byte> bytes = stackalloc byte[LongestRune];
        var index = 0;
        while (index < value.Length)
        {
            var read = ReadEscapes(value.AsSpan(index), bytes);
            if (read == 0)
            {
                text.Append(value[index] == '+' && plusIsSpace ? ' ' : value[index]);
                index++;
                continue;
            }

            var isText = Rune.DecodeFromUtf8(bytes[..read], out var rune, out var used) == OperationStatus.Done;
            used = isText ? used : 1;
            if (isText && !keptEscapes.Contains(bytes[0]))
            {
                text.Append(rune.ToString());
            }
            else
            {
                text.Append(value, index, used * EscapeLength);
            }

            index += used * EscapeLength;
        }

        return text.ToString();
    }

    private static int ReadEscapes(ReadOnlySpan<char> value, Span<byte> bytes)
    {
        var read = 0;
        while (read < bytes.Length
            && value.Length >= EscapeLength
            && value[0] == '%'
            && Convert.FromHexString(value.Slice(1, 2), bytes[read..], out _, out _) == OperationStatus.Done)
        {
            read++;
            value = value[EscapeLength..];
        }

        return read;
    }
}
