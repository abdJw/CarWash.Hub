using CarWash.Hub.Application.Abstractions.Services;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace CarWash.Hub.Infrastructure.Email;

/// <summary>Sends plain-text e-mail through the configured SMTP account.</summary>
/// <remarks>
/// Layer: Infrastructure. A new connection per message: notifications are rare, and a pooled
/// connection on shared hosting would only go stale. The connection is always encrypted.
/// </remarks>
/// <param name="options">The SMTP account.</param>
public sealed class SmtpEmailSender(IOptionsMonitor<EmailOptions> options) : IEmailSender
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    /// <inheritdoc />
    public bool IsEnabled => options.CurrentValue.Enabled;

    /// <inheritdoc />
    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        var settings = options.CurrentValue;
        if (!settings.Enabled || message.To.Count == 0)
        {
            return;
        }

        using var mime = new MimeMessage();
        mime.From.Add(new MailboxAddress(settings.FromName, settings.FromAddress!));
        foreach (var recipient in message.To)
        {
            mime.To.Add(MailboxAddress.Parse(recipient));
        }

        // MimeKit encodes header values itself; line breaks are removed anyway so nothing a visitor
        // typed can ever start a header of its own.
        mime.Subject = SingleLine(message.Subject);
        mime.Body = new TextPart("plain") { Text = message.Body };

        // Host and FromAddress are required by EmailOptions validation whenever sending is enabled.
        using var client = new SmtpClient { Timeout = (int)Timeout.TotalMilliseconds };
        var security = settings.Security == SmtpSecurity.SslOnConnect ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;
        await client.ConnectAsync(settings.Host!, settings.Port, security, cancellationToken).ConfigureAwait(false);
        if (!string.IsNullOrEmpty(settings.UserName))
        {
            await client.AuthenticateAsync(settings.UserName, settings.Password ?? string.Empty, cancellationToken).ConfigureAwait(false);
        }

        await client.SendAsync(mime, cancellationToken).ConfigureAwait(false);
        await client.DisconnectAsync(quit: true, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Removes line breaks and other control characters from a header value.</summary>
    /// <param name="value">The value.</param>
    /// <returns>One line.</returns>
    public static string SingleLine(string? value) =>
        new string((value ?? string.Empty).Select(c => char.IsControl(c) ? ' ' : c).ToArray()).Trim();
}
