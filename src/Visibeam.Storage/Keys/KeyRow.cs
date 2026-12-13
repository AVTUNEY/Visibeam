namespace Visibeam.Storage.Keys;

public sealed record KeyRow(
    Guid Id, string Name, string Hint, bool MayChange, IReadOnlyList<string> Workspaces, DateTimeOffset CreatedAt, DateTimeOffset? ExpiresAt, DateTimeOffset? LastUsedAt);
