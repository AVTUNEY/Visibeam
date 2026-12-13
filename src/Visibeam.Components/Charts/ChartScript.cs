using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Visibeam.Components.Charts;

internal sealed class ChartScript(IJSRuntime script, string factory, string module = ChartScript.Charts) : IAsyncDisposable
{
    public const string Replay = "./_content/Visibeam.Components/js/replay.js";

    private const string Charts = "./_content/Visibeam.Components/js/charts.js";

    private IJSObjectReference? _module;
    private IJSObjectReference? _chart;
    private bool _isClosed;

    public async Task DrawAsync(ElementReference element, object model)
    {
        try
        {
            _module ??= await script.InvokeAsync<IJSObjectReference>("import", module);
            if (_chart is null)
            {
                _chart = await _module.InvokeAsync<IJSObjectReference>(factory, element, model);
                if (_isClosed)
                {
                    await DisposeAsync();
                }
            }
            else
            {
                await _chart.InvokeVoidAsync("update", model);
            }
        }
        catch (JSDisconnectedException)
        {
            _chart = null;
        }
    }

    public async ValueTask DisposeAsync()
    {
        _isClosed = true;
        try
        {
            if (_chart is not null)
            {
                await _chart.InvokeVoidAsync("dispose");
                await _chart.DisposeAsync();
            }

            if (_module is not null)
            {
                await _module.DisposeAsync();
            }
        }
        catch (JSDisconnectedException)
        {
            _chart = null;
        }
    }
}
