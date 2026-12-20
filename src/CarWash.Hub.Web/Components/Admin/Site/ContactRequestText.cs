using CarWash.Hub.Domain.Enums;
using CarWash.Hub.Web.Localization;
using Microsoft.Extensions.Localization;

namespace CarWash.Hub.Web.Components.Admin.Site;

/// <summary>How a contact request's status reads and looks in the dashboard.</summary>
/// <remarks>Layer: Web.</remarks>
public static class ContactRequestText
{
    /// <summary>The status's wording.</summary>
    /// <param name="localizer">The dashboard's strings.</param>
    /// <param name="status">The status.</param>
    /// <returns>The wording.</returns>
    public static string Status(IStringLocalizer localizer, ContactRequestStatus status)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        return status switch
        {
            ContactRequestStatus.New => localizer[DashboardText.ContactStatusNew],
            ContactRequestStatus.Read => localizer[DashboardText.ContactStatusRead],
            ContactRequestStatus.Replied => localizer[DashboardText.ContactStatusReplied],
            ContactRequestStatus.Archived => localizer[DashboardText.ContactStatusArchived],
            _ => localizer[DashboardText.ContactStatusSpam],
        };
    }

    /// <summary>The status chip's colour class.</summary>
    /// <param name="status">The status.</param>
    /// <returns>A <c>cw-status--*</c> class.</returns>
    public static string StatusClass(ContactRequestStatus status) => status switch
    {
        ContactRequestStatus.New => "cw-status--warning",
        ContactRequestStatus.Replied => "cw-status--good",
        ContactRequestStatus.Spam => "cw-status--critical",
        ContactRequestStatus.Archived => "cw-status--muted",
        _ => "cw-status--neutral",
    };
}
