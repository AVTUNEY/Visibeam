using Visibeam.Web.Accounts;

namespace Visibeam.Web.Features.Administration;

public abstract class AdministrationPage : PersonPage
{
    protected bool IsAllowed { get; private set; }

    protected abstract Task LoadAsync();

    protected override async Task OnInitializedAsync()
    {
        IsAllowed = Http.User.IsAdministrator();
        if (!IsAllowed)
        {
            Navigation.NotFound();
            return;
        }

        await LoadAsync();
    }
}
