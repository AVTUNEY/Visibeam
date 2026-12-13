using System.ComponentModel;

namespace Visibeam.Web.Api.Contracts;

internal sealed record BoardEdit(string Name, IReadOnlyList<BoardItem> Parts, DateTimeOffset BasedOn, string? Description = null);
