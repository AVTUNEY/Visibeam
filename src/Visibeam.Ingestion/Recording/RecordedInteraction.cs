using Visibeam.Domain.Recording;

namespace Visibeam.Ingestion.Recording;

public sealed record RecordedInteraction(
    int Number, InteractionKind Kind, DateTimeOffset At, int ViewportWidth, int PageWidth, int PageHeight, int? X, int? Y, int? Depth, string? Element);
