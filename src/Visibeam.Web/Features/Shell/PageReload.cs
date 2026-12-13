using Microsoft.JSInterop;

namespace Visibeam.Web.Features.Shell;

internal static class PageReload
{
    public static async Task ReloadAsync(this IJSRuntime browser)
    {
        try
        {
            await browser.InvokeVoidAsync("location.reload");
        }
        catch (Exception exception) when (exception is JSDisconnectedException or OperationCanceledException)
        {
            return;
        }
    }
}
