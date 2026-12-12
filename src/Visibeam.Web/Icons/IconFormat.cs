namespace Visibeam.Web.Icons;

internal static class IconFormat
{
    private const int WebpMarkAt = 8;

    public static string? Recognize(ReadOnlySpan<byte> content) => content switch
    {
        [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, ..] => "image/png",
        [0x00, 0x00, 0x01, 0x00, ..] => "image/x-icon",
        [0xFF, 0xD8, 0xFF, ..] => "image/jpeg",
        _ when content.StartsWith("GIF8"u8) => "image/gif",
        _ when content.StartsWith("RIFF"u8) && content.Length > WebpMarkAt && content[WebpMarkAt..].StartsWith("WEBP"u8) => "image/webp",
        _ => null,
    };
}
