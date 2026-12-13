namespace Visibeam.Web.Api;

internal sealed record Reading<T>(T? Value, ApiProblem? Problem)
    where T : class
{
    public static implicit operator Reading<T>(T? value) => new(value, value is null ? ApiProblems.NotFound : null);

    public static implicit operator Reading<T>(ApiProblem problem) => new(null, problem);

    public IResult ToResult() => Problem is { } problem ? problem : Results.Ok(Value);
}
