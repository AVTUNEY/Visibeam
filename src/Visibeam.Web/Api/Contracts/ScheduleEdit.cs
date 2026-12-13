using Visibeam.Domain.Signals;

namespace Visibeam.Web.Api.Contracts;

internal sealed record ScheduleEdit(ReportRhythm Rhythm, int Hour, IReadOnlyList<Guid>? Recipients = null, string? Zone = null);
