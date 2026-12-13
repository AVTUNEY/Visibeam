namespace Visibeam.Web.Api.Contracts;

internal sealed record Answer<T>(Period Period, Period? ComparedPeriod, T Now, T? Before)
    where T : class;
