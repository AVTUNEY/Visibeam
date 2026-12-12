namespace Visibeam.Components.Controls;

public sealed record MenuItem(string Text, string Href, bool IsCurrent = false, string? Detail = null);
