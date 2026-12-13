namespace Visibeam.Components.Codes;

internal static class QrCorrection
{
    private const int Field = 0x11D;

    public static byte[] Compute(IReadOnlyList<byte> data, int length)
    {
        var divisor = Divisor(length);
        var remainder = new byte[length];
        foreach (var value in data)
        {
            var factor = (byte)(value ^ remainder[0]);
            Array.Copy(remainder, 1, remainder, 0, length - 1);
            remainder[^1] = 0;
            for (var index = 0; index < length; index++)
            {
                remainder[index] ^= Multiply(divisor[index], factor);
            }
        }

        return remainder;
    }

    public static byte Multiply(byte left, byte right)
    {
        var product = 0;
        for (var bit = 7; bit >= 0; bit--)
        {
            product = (product << 1) ^ ((product >> 7) * Field);
            product ^= ((right >> bit) & 1) * left;
        }

        return (byte)product;
    }

    private static byte[] Divisor(int length)
    {
        var divisor = new byte[length];
        divisor[^1] = 1;
        byte root = 1;
        for (var round = 0; round < length; round++)
        {
            for (var index = 0; index < length; index++)
            {
                divisor[index] = Multiply(divisor[index], root);
                if (index + 1 < length)
                {
                    divisor[index] ^= divisor[index + 1];
                }
            }

            root = Multiply(root, 2);
        }

        return divisor;
    }
}
