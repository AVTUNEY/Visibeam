using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Keys;

public sealed record KeyAccess
{
    internal KeyAccess(Guid keyId, string name, string personName, bool mayChange, IReadOnlyList<WorkspaceAccess> workspaces)
    {
        KeyId = keyId;
        Name = name;
        PersonName = personName;
        MayChange = mayChange;
        Workspaces = workspaces;
    }

    public Guid KeyId { get; }

    public string Name { get; }

    public string PersonName { get; }

    public bool MayChange { get; }

    public IReadOnlyList<WorkspaceAccess> Workspaces { get; }
}
