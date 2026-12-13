using System.Text;

namespace Visibeam.Domain.Accounts;

public static class Base32
{
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
    private const int BitsPerLetter = 5;
    private const int BitsPerByte = 8;

    public static string Encode(ReadOnlySpan<byte> bytes)
    {
        var text = new StringBuilder((bytes.Length * BitsPerByte / BitsPerLetter) + 1);
        var waiting = 0;
        var bits = 0;
        foreach (var value in bytes)
        {
            waiting = (waiting << BitsPerByte) | value;
            bits += BitsPerByte;
            while (bits >= BitsPerLetter)
            {
                bits -= BitsPerLetter;
                text.Append(Alphabet[(waiting >> bits) & (Alphabet.Length - 1)]);
            }

            waiting &= (1 << bits) - 1;
        }

        return bits == 0 ? text.ToString() : text.Append(Alphabet[(waiting << (BitsPerLetter - bits)) & (Alphabet.Length - 1)]).ToString();
    }
}
