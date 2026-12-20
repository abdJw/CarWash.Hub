using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text;
using CarWash.Hub.Application.Abstractions.Persistence;
using CarWash.Hub.Application.Abstractions.Services;
using CarWash.Hub.Application.Common.Options;
using CarWash.Hub.Application.Features.Site;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CarWash.Hub.Infrastructure.Workers;

/// <summary>Who is told about new contact requests, and how often the worker looks.</summary>
/// <remarks>Layer: Infrastructure.</remarks>
public sealed class ContactNotificationOptions
{
    /// <summary>The configuration section this binds to.</summary>
    public const string SectionName = "ContactNotifications";

    /// <summary>Gets or sets the addresses that receive an e-mail per request. Empty: no e-mail.</summary>
    public string[] Recipients { get; set; } = [];

    /// <summary>Gets or sets how often new requests are looked for, in seconds.</summary>
    [Range(5, 600)]
    public int PollSeconds { get; set; } = 20;

    /// <summary>Gets or sets how far back an unsent notification is still sent, in hours.</summary>
    [Range(1, 168)]
    public int EmailWindowHours { get; set; } = 48;
}

/// <summary>
/// Notices contact requests the public site stored, updates the dashboard's badge, and e-mails them.
/// </summary>
/// <remarks>
/// Layer: Infrastructure. Runs in the dashboard host only.
/// <para>
/// The public site is a separate process, so it cannot raise an event in this one. Instead this worker
/// reads the newest request's id and the unread count every few seconds - one indexed query - and
/// publishes a <see cref="ContactRequestsChangedEvent"/> when either changes; open dashboards refresh
/// their badge from it.
/// </para>
/// <para>
/// E-mail is sent from here rather than from the public site: the request is already safe in the
/// database, a recycle cannot lose a queued message, and the SMTP password never sits on the public
/// site. A lease keeps two overlapping processes from sending the same notification twice; a request
/// is marked sent only after the server accepted it.
/// </para>
/// </remarks>
/// <param name="scopeFactory">Creates a scope per check.</param>
/// <param name="lease">Keeps one process sending.</param>
/// <param name="events">Tells open dashboards.</param>
/// <param name="emailSender">Sends the notifications.</param>
/// <param name="timeZone">Shows times in local time.</param>
/// <param name="clock">The current time.</param>
/// <param name="workerOptions">Whether background work runs in this process.</param>
/// <param name="notificationOptions">Recipients and timing.</param>
/// <param name="dashboardOptions">The dashboard's address, for the link.</param>
/// <param name="logger">Logger.</param>
public sealed class ContactRequestWorker(
    IServiceScopeFactory scopeFactory,
    IWorkerLease lease,
    IDashboardEventPublisher events,
    IEmailSender emailSender,
    IBusinessTimeZone timeZone,
    IDateTimeProvider clock,
    IOptionsMonitor<BackgroundWorkerOptions> workerOptions,
    IOptionsMonitor<ContactNotificationOptions> notificationOptions,
    IOptionsMonitor<DashboardOptions> dashboardOptions,
    ILogger<ContactRequestWorker> logger) : BackgroundService
{
    /// <summary>The lease the e-mail step holds.</summary>
    public const string LeaseName = "carwash-hub:contact-email";

    private long _latestId = -1;
    private int _unread = -1;

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!workerOptions.CurrentValue.Enabled)
        {
            return;
        }

        await Task.Yield();

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CheckAsync(stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Checking for contact requests failed; retrying at the next interval");
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(notificationOptions.CurrentValue.PollSeconds), stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    /// <summary>One check: publish a change, then send what is due.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that completes when done.</returns>
    internal async Task CheckAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var service = scope.ServiceProvider.GetRequiredService<IContactRequestService>();

        var (latestId, unread) = await service.GetLatestSummaryAsync(cancellationToken).ConfigureAwait(false);
        if (latestId != _latestId || unread != _unread)
        {
            _latestId = latestId;
            _unread = unread;
            events.Publish(new ContactRequestsChangedEvent(clock.UtcNow, latestId, unread));
        }

        var recipients = notificationOptions.CurrentValue.Recipients.Where(r => !string.IsNullOrWhiteSpace(r)).ToList();
        if (!emailSender.IsEnabled || recipients.Count == 0 || unread == 0)
        {
            return;
        }

        var handle = await lease.TryAcquireAsync(LeaseName, cancellationToken).ConfigureAwait(false);
        if (handle is null)
        {
            return;
        }

        await using (handle.ConfigureAwait(false))
        {
            var since = clock.UtcNow.AddHours(-notificationOptions.CurrentValue.EmailWindowHours);
            foreach (var request in await service.GetPendingEmailsAsync(since, 20, cancellationToken).ConfigureAwait(false))
            {
                await emailSender.SendAsync(BuildMessage(recipients, request), cancellationToken).ConfigureAwait(false);
                await service.MarkEmailedAsync(request.Id, cancellationToken).ConfigureAwait(false);
                logger.LogInformation("Contact request {Id} e-mailed to {Count} recipient(s)", request.Id, recipients.Count);
            }
        }
    }

    private EmailMessage BuildMessage(IReadOnlyList<string> recipients, ContactRequestEmailDto request)
    {
        var received = timeZone.ToLocal(request.CreatedAt).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        var baseUrl = dashboardOptions.CurrentValue.PublicBaseUrl?.TrimEnd('/');
        var link = string.IsNullOrEmpty(baseUrl) ? null : $"{baseUrl}/admin/contact-requests/{request.Id.ToString(CultureInfo.InvariantCulture)}";

        var body = new StringBuilder()
            .AppendLine("طلب تواصل جديد من الموقع · New contact request from the website")
            .AppendLine()
            .Append("الاسم / Name: ").AppendLine(request.Name)
            .Append("الهاتف / Phone: ").AppendLine(request.Phone)
            .Append("الموضوع / Topic: ").AppendLine(request.TopicText)
            .Append("لغة الصفحة / Page language: ").AppendLine(request.Language)
            .Append("الوقت / Received: ").Append(received).Append(" (").Append(timeZone.Zone.Id).AppendLine(")")
            .AppendLine()
            .AppendLine("الرسالة / Message:")
            .AppendLine(string.IsNullOrWhiteSpace(request.Message) ? "-" : request.Message);

        if (link is not null)
        {
            body.AppendLine().Append("لوحة التحكم / Dashboard: ").AppendLine(link);
        }

        var subject = $"طلب تواصل جديد #{request.Id.ToString(CultureInfo.InvariantCulture)} · New contact request: {request.TopicText}";
        return new EmailMessage(recipients, subject, body.ToString());
    }
}
