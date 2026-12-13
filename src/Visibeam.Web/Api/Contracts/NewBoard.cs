using System.ComponentModel;

namespace Visibeam.Web.Api.Contracts;

internal sealed record NewBoard(string Name, string? Description = null, IReadOnlyList<BoardItem>? Parts = null);
