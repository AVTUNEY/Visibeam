namespace Visibeam.Domain.Branding;

public sealed record LogoImage(byte[] Content, string ContentType, int Width, int Height)
{
    public const int MostBytes = 512 * 1024;

    private const int SmallestSide = 16;
    private const int LargestSide = 2048;

    public static LogoImage? Read(ReadOnlySpan<byte> file)
    {
        if (file.Length is 0 or > MostBytes)
        {
            return null;
        }

        var image = PngLogo.Read(file) ?? JpegLogo.Read(file) ?? WebpLogo.Read(file);
        return image is { Width: >= SmallestSide and <= LargestSide, Height: >= SmallestSide and <= LargestSide } ? image : null;
    }
}
