namespace Visibeam.Web.Accounts;

public readonly record struct AttemptOwner(AttemptKind Kind, string Name)
{
    private const int LongestName = 254;

    public static AttemptOwner? Account(string? email) => Named(AttemptKind.Account, email);

    public static AttemptOwner? Recovery(string? email) => Named(AttemptKind.Recovery, email);

    public static AttemptOwner Browser(string id) => new(AttemptKind.Browser, id);

    public static AttemptOwner Person(Guid id) => new(AttemptKind.Person, id.ToString());

    private static AttemptOwner? Named(AttemptKind kind, string? email)
    {
        var name = email?.Trim().ToLowerInvariant() ?? "";
        return name.Length == 0 ? null : new(kind, name.Length > LongestName ? name[..LongestName] : name);
    }
}
