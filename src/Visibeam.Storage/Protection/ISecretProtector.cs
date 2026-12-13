namespace Visibeam.Storage.Protection;

public interface ISecretProtector
{
    string Protect(Guid owner, byte[] secret);

    byte[]? Unprotect(Guid owner, string secret);
}
