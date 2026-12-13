using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.Extensions.Localization;
using Visibeam.Storage;
using Visibeam.Storage.Boards;
using Visibeam.Storage.Tenancy;
using Visibeam.Web.Accounts;
using Visibeam.Web.Features.Reports;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Boards;

public abstract class BoardScreen : ComponentBase, IDisposable
{
    private readonly CancellationTokenSource _closing = new();

    [Inject]
    public required CurrentWorkspace Workspaces { get; set; }

    [Inject]
    public required BoardService Boards { get; set; }

    [Inject]
    public required NavigationManager Navigation { get; set; }

    [Inject]
    public required IHttpContextAccessor Http { get; set; }

    [Inject]
    public required IStringLocalizer<Text> Text { get; set; }

    [Parameter]
    public required string Slug { get; set; }

    [PersistentState]
    public string? ZoneId { get; set; }

    protected string Zone => ZoneId ?? TimeZoneInfo.Utc.Id;

    protected WorkspaceAccess? Access { get; private set; }

    protected ReportAddress? Address { get; private set; }

    protected bool IsEditing { get; private set; }

    protected CancellationToken Closing => _closing.Token;

    protected abstract string ViewPath { get; }

    protected string ViewUrl => (Address! with { Path = ViewPath }).Url;

    protected string EditUrl => (Address! with { Path = Paths.Edited(ViewPath) }).Url;

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            Navigation.LocationChanged -= OnLocationChanged;
            _closing.Cancel();
            _closing.Dispose();
        }
    }

    protected abstract Task<bool> LoadAsync(WorkspaceAccess access);

    protected abstract bool CanEdit(WorkspaceAccess access);

    protected override void OnInitialized() => Navigation.LocationChanged += OnLocationChanged;

    protected override Task OnParametersSetAsync() => ShowAddressAsync();

    protected async Task<WorkspaceAccess?> RenewAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await Workspaces.FindAsync(Slug, cancellationToken);
        }
        catch (Exception exception) when (StorageFaults.IsFault(exception))
        {
            return Access;
        }
    }

    private static string PathOf(string location) => new Uri(location).AbsolutePath;

    private void OnLocationChanged(object? sender, LocationChangedEventArgs change) => _ = InvokeAsync(async () =>
    {
        try
        {
            if (Access is not null && (PathOf(change.Location) == ViewPath || PathOf(change.Location) == Paths.Edited(ViewPath)))
            {
                await ShowAddressAsync();
                StateHasChanged();
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            await DispatchExceptionAsync(exception);
        }
    });

    private async Task ShowAddressAsync()
    {
        ZoneId ??= ViewerPreferences.Read(Http.HttpContext).TimeZoneId;
        var asked = ReportAddress.Parse(new Uri(Navigation.Uri), await Workspaces.StandardRangeAsync());
        var path = PathOf(Navigation.Uri);
        if (Address?.Path == path && Access?.Slug == Slug)
        {
            Address = OfBoard(asked);
            return;
        }

        var access = await Workspaces.FindAsync(Slug, Closing);
        var isEditing = path == Paths.Edited(ViewPath);
        if (access is null || (isEditing && !CanEdit(access)) || !await LoadAsync(access))
        {
            Navigation.NotFound();
            return;
        }

        (Access, Address, IsEditing) = (access, OfBoard(asked), isEditing);
    }

    private static ReportAddress OfBoard(ReportAddress asked) =>
        new() { Path = asked.Path, Range = asked.Range, StandardRange = asked.StandardRange, Comparison = asked.Comparison };
}
