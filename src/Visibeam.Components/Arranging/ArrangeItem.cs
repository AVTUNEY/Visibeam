namespace Visibeam.Components.Arranging;

public sealed record ArrangeItem<TValue>(Guid Id, string Name, int Columns, int Level, TValue Value);
