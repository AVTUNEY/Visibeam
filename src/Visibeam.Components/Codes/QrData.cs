using System.Text;

namespace Visibeam.Components.Codes;

internal static class QrData
{
    private const int ByteMode = 4;

    public static byte[] Codewords(string text, QrVersion version)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        var bits = new List<bool>();
        Append(bits, ByteMode, 4);
        Append(bits, bytes.Length, version.LengthBits);
        foreach (var value in bytes)
        {
            Append(bits, value, 8);
        }

        var capacity = version.DataCodewords * 8;
        Append(bits, 0, Math.Min(4, capacity - bits.Count));
        Append(bits, 0, (8 - (bits.Count % 8)) % 8);
        for (var filler = 0xEC; bits.Count < capacity; filler ^= 0xEC ^ 0x11)
        {
            Append(bits, filler, 8);
        }

        byte[] data = [.. bits.Chunk(8).Select(static chunk => (byte)chunk.Aggregate(0, static (value, bit) => (value << 1) | (bit ? 1 : 0)))];
        return Interleave(data, version);
    }

    private static byte[] Interleave(byte[] data, QrVersion version)
    {
        var shorter = version.DataCodewords / version.Blocks;
        var longer = version.DataCodewords % version.Blocks;
        var blocks = new List<byte[]>();
        for (var index = 0; index < version.Blocks; index++)
        {
            var length = shorter + (index < version.Blocks - longer ? 0 : 1);
            blocks.Add([.. data.Skip(blocks.Sum(static block => block.Length)).Take(length)]);
        }

        var corrections = blocks.Select(block => QrCorrection.Compute(block, version.CorrectionPerBlock)).ToArray();
        return
        [
            .. Enumerable.Range(0, shorter + 1).SelectMany(index => blocks.Where(block => index < block.Length).Select(block => block[index])),
            .. Enumerable.Range(0, version.CorrectionPerBlock).SelectMany(index => corrections.Select(block => block[index])),
        ];
    }

    private static void Append(List<bool> bits, int value, int length)
    {
        for (var bit = length - 1; bit >= 0; bit--)
        {
            bits.Add(((value >> bit) & 1) == 1);
        }
    }
}
