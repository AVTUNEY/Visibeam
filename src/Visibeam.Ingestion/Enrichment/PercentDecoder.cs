using System.Buffers;
using System.Text;

namespace Visibeam.Ingestion.Enrichment;

internal static class PercentDecoder
{
    private const int EscapeLength = 3;
    private const int StackLimit = 512;

    private static readonly SearchValues<byte> _reserved = SearchValues.Create(";/?:@&=+$,#"u8);
    private static readonly SearchValues<byte> _none = SearchValues.Create(""u8);
    private static readonly UTF8Encoding _strictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: false);

    public static string DecodePath(string value) => Decode(value, plusIsSpace: false, _reserved);

    public static string DecodeQueryValue(string value) => Decode(value, plusIsSpace: true, _none);

    private static string Decode(string value, bool plusIsSpace, SearchValues<byte> keptEscapes)
    {
        if (!value.Contains('%', StringComparison.Ordinal) && !(plusIsSpace && value.Contains('+', StringComparison.Ordinal)))
        {
            return value;
        }

        var maxBytes = Encoding.UTF8.GetMaxByteCount(value.Length);
        byte[]? rented = null;
        var source = maxBytes <= StackLimit ? stackalloc byte[StackLimit] : rented = ArrayPool<byte>.Shared.Rent(maxBytes);
        try
        {
            var length = Encoding.UTF8.GetBytes(value, source);
            var decoded = DecodeInPlace(source[..length], plusIsSpace, keptEscapes);
            return IsValidUtf8(source[..decoded])
                ? _strictUtf8.GetString(source[..decoded])
                : BrokenEscapes.DecodeAround(value, plusIsSpace, keptEscapes);
        }
        finally
        {
            if (rented is not null)
            {
                ArrayPool<byte>.Shared.Return(rented);
            }
        }
    }

    private static int DecodeInPlace(Span<byte> bytes, bool plusIsSpace, SearchValues<byte> keptEscapes)
    {
        var written = 0;
        for (var index = 0; index < bytes.Length; index++)
        {
            var current = bytes[index];
            if (current == '%' && TryReadEscape(bytes[index..], out var decoded) && !keptEscapes.Contains(decoded))
            {
                current = decoded;
                index += EscapeLength - 1;
            }
            else if (current == '+' && plusIsSpace)
            {
                current = (byte)' ';
            }

            bytes[written++] = current;
        }

        return written;
    }

    private static bool TryReadEscape(ReadOnlySpan<byte> bytes, out byte decoded)
    {
        decoded = 0;
        return bytes.Length >= EscapeLength
            && Convert.FromHexString(bytes.Slice(1, 2), new Span<byte>(ref decoded), out _, out _) == OperationStatus.Done;
    }

    private static bool IsValidUtf8(ReadOnlySpan<byte> bytes) => System.Text.Unicode.Utf8.IsValid(bytes);
}
