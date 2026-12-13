using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Microsoft.AspNetCore.Mvc;

namespace Visibeam.Web.Api;

internal sealed record CallParameter(string Name, RangeAttribute? Range, Func<EndpointFilterInvocationContext, object?> Read)
{
    public static IEnumerable<CallParameter> Of(ParameterInfo parameter)
    {
        if (parameter.GetCustomAttribute<AsParametersAttribute>() is not null)
        {
            return parameter.ParameterType.GetProperties()
                .Where(static property => property.GetCustomAttribute<FromQueryAttribute>() is not null)
                .Select(property => new CallParameter(
                    property.GetCustomAttribute<FromQueryAttribute>()!.Name!,
                    property.GetCustomAttribute<RangeAttribute>(),
                    context => context.Arguments[parameter.Position] is { } holder ? property.GetValue(holder) : null));
        }

        return parameter.GetCustomAttribute<FromQueryAttribute>() is { } query
            ? [new(query.Name ?? parameter.Name!, parameter.GetCustomAttribute<RangeAttribute>(), context => context.Arguments[parameter.Position])]
            : [];
    }
}
