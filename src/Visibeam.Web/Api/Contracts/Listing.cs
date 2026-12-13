namespace Visibeam.Web.Api.Contracts;

internal sealed record Listing<T>(IReadOnlyList<T> Items)
    where T : class;
