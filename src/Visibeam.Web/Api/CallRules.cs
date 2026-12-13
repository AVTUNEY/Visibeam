using System.Globalization;

namespace Visibeam.Web.Api;

internal static class CallRules
{
    public static EndpointFilterDelegate Create(EndpointFilterFactoryContext factory, EndpointFilterDelegate next)
    {
        var parameters = factory.MethodInfo.GetParameters().SelectMany(CallParameter.Of).ToArray();
        string[] known = [.. parameters.Select(static parameter => parameter.Name)];
        return context => Check(context.HttpContext.Request.Query, known) is { } unknown
            ? ValueTask.FromResult<object?>(unknown)
            : Check(context, parameters) is { } invalid ? ValueTask.FromResult<object?>(invalid) : next(context);
    }

    private static ApiProblem? Check(IQueryCollection query, string[] known) =>
        query.Keys.FirstOrDefault(key => !known.Contains(key, StringComparer.Ordinal)) is { } unknown
            ? Invalid("problem.UnknownParameter", unknown, string.Join(", ", known))
            : null;

    private static ApiProblem? Check(EndpointFilterInvocationContext context, IReadOnlyList<CallParameter> parameters)
    {
        foreach (var parameter in parameters)
        {
            if (parameter.Range is { } range && !range.IsValid(parameter.Read(context)))
            {
                return Invalid("problem.OutOfRange", parameter.Name, range.Minimum, range.Maximum);
            }
        }

        return null;
    }

    private static ApiProblem Invalid(string text, params object[] values) =>
        ApiProblems.Invalid(ApiTexts.With(text, values));
}
