using Microsoft.AspNetCore.Components;
using Visibeam.Domain.Plans;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Plans;
using Visibeam.Storage.Tenancy;
using Visibeam.Web.Accounts;
using Visibeam.Web.Billing;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Plans;

public abstract class PlanChangePage : PersonPage
{
    [Inject]
    public required CurrentWorkspace Workspaces { get; set; }

    [Inject]
    public required IBilling Billing { get; set; }

    [Inject]
    public required PlanCatalogue Catalogue { get; set; }

    [Inject]
    public required PlanService Service { get; set; }

    [Inject]
    public required PlanWords Words { get; set; }

    [Parameter]
    public required string Slug { get; set; }

    [SupplyParameterFromQuery(Name = "plan")]
    public string? Code { get; set; }

    protected WorkspaceAccess? Access { get; private set; }

    protected Plan Plan { get; private set; } = null!;

    protected PlanStanding Standing { get; private set; } = null!;

    protected PlanProblem Problem { get; set; }

    protected string? ProblemText => Problem == PlanProblem.None ? null : Text[$"Plan{Problem}"].Value;

    protected Components.Formatting.ReportFormat Format => ReportFormats.In(TimeZoneInfo.Utc, Text);

    protected override async Task OnInitializedAsync()
    {
        var access = await Workspaces.FindAsync(Slug, Aborted);
        if (access is null || !access.Allows(WorkspaceRight.ManageBilling) || !Billing.TakesPayments || Catalogue.Find(Code) is not { } plan)
        {
            Navigation.NotFound();
            return;
        }

        (Access, Plan, Standing) = (access, plan, await Service.StandingAsync(access, Aborted));
    }
}
