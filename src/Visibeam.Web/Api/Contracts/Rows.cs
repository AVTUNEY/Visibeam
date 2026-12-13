namespace Visibeam.Web.Api.Contracts;

internal sealed record Rows<T>(Period Period, IReadOnlyList<T> Items)
    where T : class;
