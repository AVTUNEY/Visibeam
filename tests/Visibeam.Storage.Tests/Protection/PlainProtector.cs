using Visibeam.Storage.Protection;

namespace Visibeam.Storage.Tests.Protection;

internal sealed class PlainProtector : ISecretProtector
{
    public string Protect(Guid owner, byte[] secret) => $"{owner}:{Convert.ToBase64String(secret)}";

    public byte[]? Unprotect(Guid owner, string secret) =>
        secret.StartsWith($"{owner}:", StringComparison.Ordinal) ? Convert.FromBase64String(secret.Split(':')[1]) : null;
}
