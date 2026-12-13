using System.Buffers.Binary;
using System.Buffers.Text;
using System.Security.Cryptography;

namespace Visibeam.Ingestion.Recording;

public sealed class RecorderPasses(byte[] secret, TimeProvider clock)
{
    private const int GuidLength = 16;
    private const int ContentLength = GuidLength + GuidLength + sizeof(long) + 1;
    private const int KeyLength = 32;
    private const int NonceLength = 12;
    private const int TagLength = 16;
    private const int SealedLength = NonceLength + ContentLength + TagLength;
    private const byte ReplayFlag = 1;
    private const byte HeatmapFlag = 2;

    private static readonly TimeSpan _validFor = TimeSpan.FromHours(12);

    private readonly byte[] _key = HKDF.DeriveKey(HashAlgorithmName.SHA256, secret, KeyLength, info: "recorder pass"u8.ToArray());

    public string Seal(RecorderPass pass)
    {
        Span<byte> content = stackalloc byte[ContentLength];
        pass.SiteId.TryWriteBytes(content);
        pass.ViewId.TryWriteBytes(content[GuidLength..]);
        BinaryPrimitives.WriteInt64LittleEndian(content[(GuidLength * 2)..], pass.ViewedAt.UtcTicks);
        content[^1] = (byte)((pass.Replay ? ReplayFlag : 0) | (pass.Heatmap ? HeatmapFlag : 0));
        Span<byte> sealedPass = stackalloc byte[SealedLength];
        RandomNumberGenerator.Fill(sealedPass[..NonceLength]);
        using var cipher = new AesGcm(_key, TagLength);
        cipher.Encrypt(sealedPass[..NonceLength], content, sealedPass.Slice(NonceLength, ContentLength), sealedPass[^TagLength..]);
        return Base64Url.EncodeToString(sealedPass);
    }

    public RecorderPass? Open(string? text)
    {
        Span<byte> sealedPass = stackalloc byte[SealedLength];
        Span<byte> content = stackalloc byte[ContentLength];
        if (text is null || !Base64Url.IsValid(text, out var length) || length != SealedLength || !TryDecrypt(text, sealedPass, content))
        {
            return null;
        }

        var viewedAt = new DateTimeOffset(BinaryPrimitives.ReadInt64LittleEndian(content[(GuidLength * 2)..]), TimeSpan.Zero);
        return clock.GetUtcNow() - viewedAt > _validFor
            ? null
            : new(
                new(content[..GuidLength]),
                new(content.Slice(GuidLength, GuidLength)),
                viewedAt,
                (content[^1] & ReplayFlag) != 0,
                (content[^1] & HeatmapFlag) != 0);
    }

    private bool TryDecrypt(string text, Span<byte> sealedPass, Span<byte> content)
    {
        Base64Url.DecodeFromChars(text, sealedPass);
        using var cipher = new AesGcm(_key, TagLength);
        try
        {
            cipher.Decrypt(sealedPass[..NonceLength], sealedPass.Slice(NonceLength, ContentLength), sealedPass[^TagLength..], content);
            return true;
        }
        catch (AuthenticationTagMismatchException)
        {
            return false;
        }
    }
}
