using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Signals;

public sealed record DueSignal(WorkspaceAccess Access, Guid Id);
