namespace CarWash.Hub.Domain.Enums;

/// <summary>Where a contact-form request stands in the dashboard.</summary>
/// <remarks>Layer: Domain. Stored as <c>tinyint</c>; zero is deliberately unused.</remarks>
public enum ContactRequestStatus : byte
{
    /// <summary>Not opened yet; counted in the unread badge.</summary>
    New = 1,

    /// <summary>Opened by an admin.</summary>
    Read = 2,

    /// <summary>The sender has been answered.</summary>
    Replied = 3,

    /// <summary>Done with and filed away.</summary>
    Archived = 4,

    /// <summary>Judged to be spam; never emailed.</summary>
    Spam = 5,
}
