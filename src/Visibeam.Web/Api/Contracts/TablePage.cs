namespace Visibeam.Web.Api.Contracts;

internal sealed record TablePage<T>(Period Period, Period? ComparedPeriod, IReadOnlyList<T> Items, long Total, int Page, int Limit)
    where T : class;
