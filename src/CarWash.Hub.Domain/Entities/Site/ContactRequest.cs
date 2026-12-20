using CarWash.Hub.Domain.Common;
using CarWash.Hub.Domain.Enums;

namespace CarWash.Hub.Domain.Entities.Site;

/// <summary>A message sent through the public site's contact form.</summary>
/// <remarks>
/// Layer: Domain. Plain text throughout; it is shown encoded and e-mailed as plain text. Deleting one
/// removes it for good, for the sender's privacy.
/// </remarks>
public class ContactRequest : BaseEntity<long>
{
    /// <summary>The longest name.</summary>
    public const int NameMaxLength = 100;

    /// <summary>The longest phone number as typed.</summary>
    public const int PhoneMaxLength = 32;

    /// <summary>The longest phone number reduced to digits.</summary>
    public const int PhoneDigitsMaxLength = 20;

    /// <summary>The longest topic.</summary>
    public const int TopicMaxLength = 300;

    /// <summary>The longest message.</summary>
    public const int MessageMaxLength = 2000;

    /// <summary>The longest IP address (IPv6).</summary>
    public const int IpAddressMaxLength = 45;

    /// <summary>The longest user agent kept.</summary>
    public const int UserAgentMaxLength = 256;

    /// <summary>The longest admin note.</summary>
    public const int NoteMaxLength = 1000;

    /// <summary>Gets or sets the sender's name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets the phone number as typed.</summary>
    public string Phone { get; set; } = string.Empty;

    /// <summary>Gets or sets the phone number's digits, for the per-number limit.</summary>
    public string PhoneDigits { get; set; } = string.Empty;

    /// <summary>Gets or sets the topic chosen, as it read when sent.</summary>
    public string TopicText { get; set; } = string.Empty;

    /// <summary>Gets or sets the message, if any.</summary>
    public string? Message { get; set; }

    /// <summary>Gets or sets the language the page was in: <c>ar</c> or <c>en</c>.</summary>
    public string Language { get; set; } = "ar";

    /// <summary>Gets or sets the sender's IP address (an IPv6 address reduced to its /64).</summary>
    public string IpAddress { get; set; } = string.Empty;

    /// <summary>Gets or sets the sender's browser.</summary>
    public string? UserAgent { get; set; }

    /// <summary>Gets or sets where it stands.</summary>
    public ContactRequestStatus Status { get; set; } = ContactRequestStatus.New;

    /// <summary>Gets or sets the admin's note.</summary>
    public string? AdminNote { get; set; }

    /// <summary>Gets or sets when an admin last changed its status.</summary>
    public DateTimeOffset? HandledAt { get; set; }

    /// <summary>Gets or sets who last changed its status.</summary>
    public Guid? HandledBy { get; set; }

    /// <summary>Gets or sets when the notification e-mail went out; null until it has.</summary>
    public DateTimeOffset? EmailSentAt { get; set; }

    /// <summary>Gets or sets when it was received.</summary>
    public DateTimeOffset CreatedAt { get; set; }
}
