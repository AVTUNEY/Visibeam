namespace Visibeam.Domain.Events;

public sealed record ReferrerBrand(string Name, params IReadOnlyList<string> Domains);
