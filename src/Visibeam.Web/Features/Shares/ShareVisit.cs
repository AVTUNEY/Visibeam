using Microsoft.AspNetCore.Components;
using Visibeam.Domain.Sharing;
using Visibeam.Storage.Shares;
using Visibeam.Web.Accounts;

namespace Visibeam.Web.Features.Shares;

public sealed class ShareVisit(ShareDirectory shares)
{
    [PersistentState]
    public string? Token { get; set; }

    [PersistentState]
    public string? Proof { get; set; }

    [PersistentState]
    public bool IsBlocked { get; set; }

    public string Theme { get; private set; } = ViewerPreferences.SystemTheme;

    public bool IsOpen { get; private set; }

    public async Task<ShareOpening?> OpenAsync(CancellationToken cancellationToken)
    {
        if (Token is not { } token || IsBlocked)
        {
            return null;
        }

        var opening = await shares.OpenAsync(token, Proof, cancellationToken);
        Theme = (opening?.Theme ?? ShareTheme.System).ToString().ToLowerInvariant();
        IsOpen = opening is { NeedsPassword: false };
        return opening;
    }
}
