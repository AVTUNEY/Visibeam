using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Accounts;

public abstract class PersonPage : ComponentBase
{
    [Inject]
    public required NavigationManager Navigation { get; set; }

    [Inject]
    public required IStringLocalizer<Text> Text { get; set; }

    [CascadingParameter]
    public HttpContext Http { get; set; } = null!;

    [SupplyParameterFromQuery(Name = "done")]
    public string? Done { get; set; }

    protected CancellationToken Aborted => Http.RequestAborted;

    protected Guid PersonId => Http.User.PersonId() ?? Guid.Empty;

    protected string? DoneText => Done == "saved" ? Text["Saved"].Value : null;

    protected void Finish(string path) => Navigation.NavigateTo($"{path}?done=saved");
}
