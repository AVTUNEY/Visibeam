using Visibeam.Domain.Events;

namespace Visibeam.Domain.Reporting;

public sealed record PropertyFilter(PropertyOwner Owner, string Key, PropertyKind Kind, PropertyOperator Operator, string Value)
{
    private static readonly Dictionary<PropertyKind, PropertyOperator[]> _operators = new()
    {
        [PropertyKind.Text] =
            [PropertyOperator.Is, PropertyOperator.IsNot, PropertyOperator.Contains, PropertyOperator.DoesNotContain, PropertyOperator.Matches, PropertyOperator.DoesNotMatch],
        [PropertyKind.Number] =
            [PropertyOperator.Is, PropertyOperator.IsNot, PropertyOperator.Above, PropertyOperator.AtLeast, PropertyOperator.Below, PropertyOperator.AtMost],
        [PropertyKind.Boolean] = [PropertyOperator.Is, PropertyOperator.IsNot],
        [PropertyKind.Date] = [PropertyOperator.Is, PropertyOperator.Before, PropertyOperator.After],
        [PropertyKind.List] = [PropertyOperator.Contains, PropertyOperator.DoesNotContain],
    };

    public static IReadOnlyList<PropertyOperator> OperatorsFor(PropertyKind kind) => _operators[kind];

    public bool IsValid => Key.Length > 0 && Value.Length > 0 && _operators.TryGetValue(Kind, out var allowed) && allowed.Contains(Operator) && Kind switch
    {
        PropertyKind.Number => PropertyValues.TryNumber(Value, out _),
        PropertyKind.Date => PropertyValues.TryDate(Value, out _),
        PropertyKind.Boolean => Value is "true" or "false",
        _ => true,
    };
}
