using Visibeam.Domain.Signals;

namespace Visibeam.Storage.Signals;

public sealed record ReportScheduleDraft(ReportRhythm Rhythm, int Hour, IReadOnlyCollection<Guid> Recipients);
