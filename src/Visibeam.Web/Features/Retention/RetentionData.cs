using Visibeam.Analytics.Retention;

namespace Visibeam.Web.Features.Retention;

public sealed record RetentionData(IReadOnlyList<RetentionDay>? Days);
