using System.Security.Cryptography;
using System.Text;

namespace Visibeam.Web.Protection;

internal sealed class KeyRingCipher(ProtectionOptions options)
{
    private const int KeyLength = 32;

    private static readonly byte[] _purpose = "key ring"u8.ToArray();

    private readonly byte[] _key = HKDF.DeriveKey(HashAlgorithmName.SHA256, Encoding.UTF8.GetBytes(options.Secret), KeyLength, info: _purpose);

    public byte[] Encrypt(byte[] plain)
    {
        var nonce = RandomNumberGenerator.GetBytes(AesGcm.NonceByteSizes.MaxSize);
        var tag = new byte[AesGcm.TagByteSizes.MaxSize];
        var hidden = new byte[plain.Length];
        using var cipher = new AesGcm(_key, tag.Length);
        cipher.Encrypt(nonce, plain, hidden, tag);
        return [.. nonce, .. tag, .. hidden];
    }

    public byte[] Decrypt(byte[] sealedText)
    {
        var tagStart = AesGcm.NonceByteSizes.MaxSize;
        var textStart = tagStart + AesGcm.TagByteSizes.MaxSize;
        var plain = new byte[sealedText.Length - textStart];
        using var cipher = new AesGcm(_key, textStart - tagStart);
        cipher.Decrypt(sealedText.AsSpan(0, tagStart), sealedText.AsSpan(textStart), sealedText.AsSpan(tagStart, textStart - tagStart), plain);
        return plain;
    }
}
