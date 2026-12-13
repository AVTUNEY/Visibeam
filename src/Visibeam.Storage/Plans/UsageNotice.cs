using Visibeam.Domain.Plans;
using Visibeam.Storage.Signals;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Plans;

public sealed record UsageNotice(WorkspaceAccess Access, IReadOnlyList<SignalMember> Owners, Plan Plan, EventUsage Usage, UsageLevel Level);
