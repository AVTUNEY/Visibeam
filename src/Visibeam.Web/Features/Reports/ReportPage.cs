using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.Extensions.Localization;
using Microsoft.JSInterop;
using Visibeam.Storage;
using Visibeam.Storage.Tenancy;
using Visibeam.Web.Accounts;
using Visibeam.Web.Features.Shares;
using Visibeam.Web.Features.Shell;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Reports;

public abstract class ReportPage<TData> : ComponentBase, IDisposable
    where TData : class
{
    private static readonly TimeSpan _waitingInterval = TimeSpan.FromSeconds(3);

    private readonly CancellationTokenSource _closing = new();

    [Inject]
    public required SiteContexts Contexts { get; set; }

    [Inject]
    public required ReportRunner Runner { get; set; }

    [Inject]
    public required NavigationManager Navigation { get; set; }

    [Inject]
    public required IJSRuntime Browser { get; set; }

    [Inject]
    public required IHttpContextAccessor Http { get; set; }

    [Inject]
    public required IStringLocalizer<Text> Text { get; set; }

    [Parameter]
    public required string Slug { get; set; }

    [Parameter]
    public Guid SiteId { get; set; }

    [CascadingParameter]
    public ShareVisit? Visit { get; set; }

    [PersistentState]
    public ReportState<TData>? State { get; set; }

    [PersistentState]
    public string? ZoneId { get; set; }

    protected SiteContext? Context { get; private set; }

    protected ReportAddress? Address { get; private set; }

    protected bool IsLoading { get; private set; }

    protected virtual TimeSpan RefreshInterval => TimeSpan.FromSeconds(30);

    protected CancellationToken Closing => _closing.Token;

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

    protected abstract Task<TData> LoadAsync(ReportRequest request, CancellationToken cancellationToken);

    protected virtual bool IsOutOfDate(ReportState<TData> state) => state.Range.Until > state.LoadedAt;

    protected override void OnInitialized() => Navigation.LocationChanged += OnLocationChanged;

    protected override Task OnParametersSetAsync() => ShowAddressAsync();

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender)
        {
            _ = InvokeAsync(KeepFreshAsync);
        }
    }

    protected async Task ReloadContextAsync()
    {
        ZoneId ??= ViewerPreferences.Read(Http.HttpContext).TimeZoneId;
        Context = Visit is null ? await Contexts.OpenAsync(Slug, SiteId, ZoneId, Closing) : await Contexts.OpenAsync(Visit, Closing);
    }

    protected async Task RefreshAsync()
    {
        if (Context is not { } context || Address is not { } address)
        {
            return;
        }

        IsLoading = true;
        StateHasChanged();
        var request = await Runner.PrepareAsync(context, address, Closing);
        var data = request.IsWaiting || context.Misses(address) ? null : await LoadAsync(request, Closing);
        if (Address?.Url == address.Url)
        {
            State = new(address.Url, request.Now, request.Scope.Range, request.Before?.Range, request.Unit, request.Activity, data);
            IsLoading = false;
            StateHasChanged();
        }
    }

    private void OnLocationChanged(object? sender, LocationChangedEventArgs change) => _ = InvokeAsync(async () =>
    {
        try
        {
            if (new Uri(change.Location).AbsolutePath == Address?.Path)
            {
                await ShowAddressAsync();
            }
        }
        catch (AccessChangedException)
        {
            await Browser.ReloadAsync();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            await DispatchExceptionAsync(exception);
        }
    });

    private async Task ShowAddressAsync()
    {
        var wanted = ReportAddress.Parse(new Uri(Navigation.Uri), Visit is null ? await Contexts.StandardRangeAsync() : null);
        Address = Context?.Limit(wanted) ?? wanted;
        if (Context is null || (Visit is null && (Context.Access.Slug != Slug || Context.Site.Id != SiteId)))
        {
            await ReloadContextAsync();
            if (Context is null)
            {
                await LeaveAsync();
                return;
            }

            Address = Context.Limit(wanted);
        }

        if (State?.Url != Address.Url)
        {
            await RefreshAsync();
        }
    }

    private async Task LeaveAsync()
    {
        if (await Contexts.IsClosedAsync(Slug, Closing))
        {
            Navigation.NavigateTo(Paths.Workspace(Slug));
            return;
        }

        Navigation.NotFound();
    }

    private async Task<bool> IsStillOpenAsync()
    {
        try
        {
            await ReloadContextAsync();
        }
        catch (Exception exception) when (StorageFaults.IsFault(exception))
        {
            return true;
        }

        return Context is not null;
    }

    private async Task KeepFreshAsync()
    {
        try
        {
            while (!_closing.IsCancellationRequested)
            {
                await Task.Delay(State is { IsWaiting: true } ? _waitingInterval : RefreshInterval, _closing.Token);
                if (!await IsStillOpenAsync())
                {
                    await Browser.ReloadAsync();
                    return;
                }

                if (State is { } state && IsOutOfDate(state))
                {
                    await RefreshAsync();
                }
            }
        }
        catch (OperationCanceledException)
        {
            IsLoading = false;
        }
        catch (AccessChangedException)
        {
            await Browser.ReloadAsync();
        }
        catch (Exception exception)
        {
            await DispatchExceptionAsync(exception);
        }
    }
}
