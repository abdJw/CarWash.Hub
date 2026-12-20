namespace CarWash.Hub.Application.Abstractions.Services;

/// <summary>Sends plain-text e-mail.</summary>
/// <remarks>
/// Layer: Application. Implemented over SMTP in Infrastructure. Plain text only: nothing a visitor
/// typed is ever rendered as HTML in a mail client.
/// </remarks>
public interface IEmailSender
{
    /// <summary>Gets a value indicating whether sending is configured and switched on.</summary>
    bool IsEnabled { get; }

    /// <summary>Sends one message.</summary>
    /// <param name="message">The message.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that completes when the server has accepted it.</returns>
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}

/// <summary>A plain-text e-mail.</summary>
/// <param name="To">The recipients.</param>
/// <param name="Subject">The subject; line breaks are removed.</param>
/// <param name="Body">The plain-text body.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record EmailMessage(IReadOnlyList<string> To, string Subject, string Body);
