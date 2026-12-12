using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.Extensions.Localization;
using Microsoft.JSInterop;
using Npgsql;
using Visibeam.Web.Accounts;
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
        Context = await Contexts.OpenAsync(Slug, SiteId, ZoneId, Closing);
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
        var data = request.IsWaiting ? null : await LoadAsync(request, Closing);
        if (Address?.Url == address.Url)
        {
            State = new(address.Url, request.Now, request.Scope.Range, request.Before?.Range, request.Unit, request.Activity, data);
            IsLoading = false;
            StateHasChanged();
        }
    }

    private void OnLocationChanged(object? sender, LocationChangedEventArgs change) => _ = InvokeAsync(async () =>
    {
        if (new Uri(change.Location).AbsolutePath == Address?.Path)
        {
            await ShowAddressAsync();
        }
    });

    private async Task ShowAddressAsync()
    {
        Address = ReportAddress.Parse(new Uri(Navigation.Uri));
        if (Context?.Access.Slug != Slug || Context.Site.Id != SiteId)
        {
            await ReloadContextAsync();
            if (Context is null)
            {
                Navigation.NotFound();
                return;
            }
        }

        if (State?.Url != Address.Url)
        {
            await RefreshAsync();
        }
    }

    private async Task CatchUpWithBrowserAsync()
    {
        var shown = await Browser.GetValueAsync<string>("location.href", Closing);
        if (shown != Navigation.Uri)
        {
            Navigation.NavigateTo(shown, replace: true);
        }
    }

    private async Task<bool> IsStillOpenAsync()
    {
        try
        {
            await ReloadContextAsync();
        }
        catch (NpgsqlException)
        {
            return true;
        }

        return Context is not null;
    }

    private async Task KeepFreshAsync()
    {
        try
        {
            await CatchUpWithBrowserAsync();
            while (!_closing.IsCancellationRequested)
            {
                await Task.Delay(State is { IsWaiting: true } ? _waitingInterval : RefreshInterval, _closing.Token);
                if (!await IsStillOpenAsync())
                {
                    Navigation.Refresh(forceReload: true);
                    return;
                }

                if (State is { } state && IsOutOfDate(state))
                {
                    await RefreshAsync();
                }
            }
        }
        catch (Exception exception) when (exception is OperationCanceledException or JSDisconnectedException)
        {
            IsLoading = false;
        }
    }
}
