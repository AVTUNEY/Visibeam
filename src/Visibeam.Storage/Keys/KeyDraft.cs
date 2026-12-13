namespace Visibeam.Storage.Keys;

public sealed record KeyDraft(string Name, bool MayChange, IReadOnlyCollection<Guid> Workspaces, DateTimeOffset? ExpiresAt);
