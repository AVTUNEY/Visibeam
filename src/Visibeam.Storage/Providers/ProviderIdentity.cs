namespace Visibeam.Storage.Providers;

public sealed record ProviderIdentity(string Provider, string Issuer, string Subject, string? Email, bool IsEmailVerified, string? Name);
