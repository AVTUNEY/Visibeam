namespace Visibeam.Web.Api.Contracts;

internal sealed record DashboardEdit(IReadOnlyList<BoardItem> Parts, DateTimeOffset? BasedOn = null);
