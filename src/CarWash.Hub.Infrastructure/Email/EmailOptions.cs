using System.ComponentModel.DataAnnotations;

namespace CarWash.Hub.Infrastructure.Email;

/// <summary>How the connection to the SMTP server is secured.</summary>
/// <remarks>Layer: Infrastructure.</remarks>
public enum SmtpSecurity
{
    /// <summary>Plain connection upgraded with STARTTLS (port 587). Required, not optional.</summary>
    StartTls = 1,

    /// <summary>TLS from the first byte (port 465).</summary>
    SslOnConnect = 2,
}

/// <summary>The SMTP account the dashboard host sends notifications through.</summary>
/// <remarks>
/// Layer: Infrastructure. Off until configured: with <see cref="Enabled"/> false nothing is sent and
/// contact requests still appear in the dashboard. The password belongs in the server's own settings
/// file or a secret store, never in the repository.
/// </remarks>
public sealed class EmailOptions : IValidatableObject
{
    /// <summary>The configuration section this binds to.</summary>
    public const string SectionName = "Email";

    /// <summary>Gets or sets a value indicating whether e-mail is sent.</summary>
    public bool Enabled { get; set; }

    /// <summary>Gets or sets the SMTP server.</summary>
    public string? Host { get; set; }

    /// <summary>Gets or sets the SMTP port.</summary>
    [Range(1, 65535)]
    public int Port { get; set; } = 587;

    /// <summary>Gets or sets how the connection is secured. Plain-text SMTP is not offered.</summary>
    public SmtpSecurity Security { get; set; } = SmtpSecurity.StartTls;

    /// <summary>Gets or sets the account name, or null for no authentication.</summary>
    public string? UserName { get; set; }

    /// <summary>Gets or sets the account password.</summary>
    public string? Password { get; set; }

    /// <summary>Gets or sets the sender address.</summary>
    public string? FromAddress { get; set; }

    /// <summary>Gets or sets the sender's display name.</summary>
    public string FromName { get; set; } = "Cloud Route Tech";

    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!Enabled)
        {
            yield break;
        }

        if (string.IsNullOrWhiteSpace(Host))
        {
            yield return new ValidationResult("Email:Host is required when Email:Enabled is true.", [nameof(Host)]);
        }

        if (string.IsNullOrWhiteSpace(FromAddress) || !FromAddress.Contains('@', StringComparison.Ordinal))
        {
            yield return new ValidationResult("Email:FromAddress must be an e-mail address when Email:Enabled is true.", [nameof(FromAddress)]);
        }
    }
}
