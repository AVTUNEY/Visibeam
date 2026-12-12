namespace Visibeam.Domain.Text;

public static class SafeText
{
    private const char Replacement = '�';

    public static string? Clean(string? value, int maxLength)
    {
        if (string.IsNullOrEmpty(value))
        {
            return null;
        }

        var length = Math.Min(value.Length, maxLength);
        if (length < value.Length && length > 0 && char.IsHighSurrogate(value[length - 1]))
        {
            length--;
        }

        return IsStorable(value.AsSpan(0, length)) ? Cut(value, length) : Repair(value.AsSpan(0, length));
    }

    private static string Cut(string value, int length) => length == value.Length ? value : value[..length];

    private static bool IsStorable(ReadOnlySpan<char> value)
    {
        for (var index = 0; index < value.Length; index++)
        {
            if (value[index] == '\0')
            {
                return false;
            }

            if (char.IsSurrogate(value[index]))
            {
                if (index + 1 >= value.Length || !char.IsSurrogatePair(value[index], value[index + 1]))
                {
                    return false;
                }

                index++;
            }
        }

        return true;
    }

    private static string? Repair(ReadOnlySpan<char> value)
    {
        var buffer = new char[value.Length];
        var written = 0;
        for (var index = 0; index < value.Length; index++)
        {
            var current = value[index];
            if (current == '\0')
            {
                continue;
            }

            if (char.IsHighSurrogate(current) && index + 1 < value.Length && char.IsLowSurrogate(value[index + 1]))
            {
                buffer[written++] = current;
                buffer[written++] = value[++index];
                continue;
            }

            buffer[written++] = char.IsSurrogate(current) ? Replacement : current;
        }

        return written == 0 ? null : new string(buffer, 0, written);
    }
}
