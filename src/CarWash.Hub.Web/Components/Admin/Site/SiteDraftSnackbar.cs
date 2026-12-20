using CarWash.Hub.Web.Localization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using MudBlazor;

namespace CarWash.Hub.Web.Components.Admin.Site;

/// <summary>The message shown after a site CMS edit is saved.</summary>
/// <remarks>
/// Layer: Web. Edits go into the draft and the public site shows only published versions, so a plain
/// "Saved" reads as if the site had changed. This message says it has not yet, and offers a way to
/// the Publish button.
/// </remarks>
public static class SiteDraftSnackbar
{
    /// <summary>Shows that a change was saved in the draft, with a link to publishing.</summary>
    /// <param name="snackbar">The snackbar service.</param>
    /// <param name="localizer">The dashboard's words.</param>
    /// <param name="navigation">Navigates to the overview, where Publish is.</param>
    /// <param name="message">The message; the general "saved in the draft" one when null.</param>
    public static void SavedToDraft(this ISnackbar snackbar, IStringLocalizer<DashboardResource> localizer, NavigationManager navigation, string? message = null)
    {
        ArgumentNullException.ThrowIfNull(snackbar);
        ArgumentNullException.ThrowIfNull(localizer);
        ArgumentNullException.ThrowIfNull(navigation);

        snackbar.Add(message ?? localizer[DashboardText.SiteSavedToDraft], Severity.Success, options =>
        {
            options.VisibleStateDuration = 8_000;
            options.Action = localizer[DashboardText.SiteGoToPublish];
            options.OnClick = _ =>
            {
                navigation.NavigateTo("admin/site");
                return Task.CompletedTask;
            };
        });
    }
}
