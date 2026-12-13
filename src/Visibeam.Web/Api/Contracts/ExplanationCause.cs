namespace Visibeam.Web.Api.Contracts;

internal sealed record ExplanationCause(NamedValue Value, long Now, long Before, long Difference, double? ShareOfDifference);
