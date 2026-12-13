using Visibeam.Domain.Reporting;

namespace Visibeam.Web.Api.Contracts;

internal sealed record Series<T>(Period Period, Period? ComparedPeriod, BucketUnit Unit, IReadOnlyList<T> Points, IReadOnlyList<T>? PointsBefore)
    where T : class;
