using Visibeam.Domain.Signals;

namespace Visibeam.Storage.Signals;

public sealed record AlertRuleDraft(AlertCondition Condition, IReadOnlyCollection<Guid> Recipients);
