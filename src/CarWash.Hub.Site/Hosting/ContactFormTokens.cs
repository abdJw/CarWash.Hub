using System.Globalization;
using System.Security.Cryptography;
using CarWash.Hub.Application.Abstractions.Services;
using Microsoft.AspNetCore.DataProtection;

namespace CarWash.Hub.Site.Hosting;

/// <summary>What a submitted form's timing token says.</summary>
/// <remarks>Layer: Site.</remarks>
public enum ContactTimingCheck
{
    /// <summary>A person's pace.</summary>
    Valid = 1,

    /// <summary>Sent faster than anyone can type: a script.</summary>
    TooFast = 2,

    /// <summary>Missing, forged or older than its lifetime: the page must be reloaded.</summary>
    Expired = 3,
}

/// <summary>Signs the moment a contact form was served, to tell people from scripts.</summary>
/// <remarks>
/// Layer: Site. The form carries a signed, time-limited token holding the time it was rendered. A
/// submission within <see cref="MinimumFillTime"/> of that is a script; one without a valid token, or
/// older than <see cref="Lifetime"/>, is asked to reload. Signed with the site's Data Protection keys,
/// so it cannot be forged or replayed after it expires.
/// </remarks>
/// <param name="provider">Data Protection.</param>
/// <param name="clock">The current time.</param>
public sealed class ContactFormTokens(IDataProtectionProvider provider, IDateTimeProvider clock)
{
    /// <summary>The fastest a person fills the form in.</summary>
    public static readonly TimeSpan MinimumFillTime = TimeSpan.FromSeconds(3);

    /// <summary>How long a served form stays valid.</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(6);

    private readonly ITimeLimitedDataProtector _protector = provider.CreateProtector("CarWash.Hub.Site.ContactForm.v1").ToTimeLimitedDataProtector();

    /// <summary>Issues a token for a form being rendered now.</summary>
    /// <returns>The token.</returns>
    public string Issue() =>
        _protector.Protect(clock.UtcNow.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture), Lifetime);

    /// <summary>Checks a submitted token.</summary>
    /// <param name="token">The token from the form.</param>
    /// <returns>Whether the submission came at a person's pace.</returns>
    public ContactTimingCheck Check(string? token)
    {
        if (string.IsNullOrEmpty(token) || token.Length > 1024)
        {
            return ContactTimingCheck.Expired;
        }

        try
        {
            var issued = DateTimeOffset.FromUnixTimeMilliseconds(long.Parse(_protector.Unprotect(token), CultureInfo.InvariantCulture));
            return clock.UtcNow - issued < MinimumFillTime ? ContactTimingCheck.TooFast : ContactTimingCheck.Valid;
        }
        catch (Exception exception) when (exception is CryptographicException or FormatException or OverflowException)
        {
            return ContactTimingCheck.Expired;
        }
    }
}
