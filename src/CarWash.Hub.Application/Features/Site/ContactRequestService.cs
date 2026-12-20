using CarWash.Hub.Application.Abstractions.Persistence;
using CarWash.Hub.Application.Abstractions.Services;
using CarWash.Hub.Application.Common.Constants;
using CarWash.Hub.Application.Common.Options;
using CarWash.Hub.Application.Common.Specifications;
using CarWash.Hub.Application.Common.Validation;
using CarWash.Hub.Application.Exceptions;
using CarWash.Hub.Application.Features.Admin;
using CarWash.Hub.Application.Features.Site.Catalog;
using CarWash.Hub.Domain.Entities.Site;
using CarWash.Hub.Domain.Enums;
using FluentValidation;
using Microsoft.Extensions.Options;

namespace CarWash.Hub.Application.Features.Site;

/// <summary>A message from the public contact form.</summary>
/// <remarks>Layer: Application. The site host fills in the language, address and browser.</remarks>
public sealed record SubmitContactRequest
{
    /// <summary>Gets the sender's name.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Gets the phone number as typed.</summary>
    public string Phone { get; init; } = string.Empty;

    /// <summary>Gets the chosen topic's wording.</summary>
    public string Topic { get; init; } = string.Empty;

    /// <summary>Gets the message.</summary>
    public string? Message { get; init; }

    /// <summary>Gets the page's language, <c>ar</c> or <c>en</c>.</summary>
    public string Language { get; init; } = SiteCatalog.Arabic;

    /// <summary>Gets the sender's address, already normalised by the host.</summary>
    public string IpAddress { get; init; } = string.Empty;

    /// <summary>Gets the sender's browser.</summary>
    public string? UserAgent { get; init; }
}

/// <summary>What happened to a submitted message.</summary>
/// <remarks>Layer: Application.</remarks>
public enum ContactSubmitOutcome
{
    /// <summary>Stored.</summary>
    Accepted = 1,

    /// <summary>Refused: this phone or address has sent too many today.</summary>
    LimitReached = 2,
}

/// <summary>A contact request in the dashboard's list.</summary>
/// <param name="Id">The request.</param>
/// <param name="Name">The sender.</param>
/// <param name="Phone">The phone.</param>
/// <param name="TopicText">The topic.</param>
/// <param name="Preview">The start of the message.</param>
/// <param name="Language">The page's language.</param>
/// <param name="Status">Where it stands.</param>
/// <param name="CreatedAt">When it arrived.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record ContactRequestSummaryDto(long Id, string Name, string Phone, string TopicText, string? Preview, string Language, ContactRequestStatus Status, DateTimeOffset CreatedAt);

/// <summary>A contact request in full.</summary>
/// <param name="Id">The request.</param>
/// <param name="Name">The sender.</param>
/// <param name="Phone">The phone.</param>
/// <param name="PhoneDigits">The phone's digits, international.</param>
/// <param name="TopicText">The topic.</param>
/// <param name="Message">The message.</param>
/// <param name="Language">The page's language.</param>
/// <param name="IpAddress">The sender's address.</param>
/// <param name="UserAgent">The sender's browser.</param>
/// <param name="Status">Where it stands.</param>
/// <param name="AdminNote">The admin's note.</param>
/// <param name="HandledAt">When its status last changed.</param>
/// <param name="EmailSentAt">When the notification went out.</param>
/// <param name="CreatedAt">When it arrived.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record ContactRequestDto(
    long Id, string Name, string Phone, string PhoneDigits, string TopicText, string? Message, string Language, string IpAddress, string? UserAgent,
    ContactRequestStatus Status, string? AdminNote, DateTimeOffset? HandledAt, DateTimeOffset? EmailSentAt, DateTimeOffset CreatedAt);

/// <summary>A page of contact requests, with counts per status.</summary>
/// <param name="Items">The requests, newest first.</param>
/// <param name="HasMore">Whether more match.</param>
/// <param name="Counts">How many there are in each status.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record ContactRequestListDto(IReadOnlyList<ContactRequestSummaryDto> Items, bool HasMore, IReadOnlyDictionary<ContactRequestStatus, int> Counts);

/// <summary>Which contact requests to list.</summary>
/// <remarks>Layer: Application.</remarks>
public sealed record ContactRequestQuery
{
    /// <summary>The most a page shows.</summary>
    public const int MaxTake = 500;

    /// <summary>Gets one status, or null for all but spam.</summary>
    public ContactRequestStatus? Status { get; init; }

    /// <summary>Gets text to find in the name, phone, topic or message.</summary>
    public string? Search { get; init; }

    /// <summary>Gets how many to show.</summary>
    public int Take { get; init; } = 50;
}

/// <summary>The notification e-mail for one request.</summary>
/// <param name="Id">The request.</param>
/// <param name="Name">The sender.</param>
/// <param name="Phone">The phone.</param>
/// <param name="TopicText">The topic.</param>
/// <param name="Message">The message.</param>
/// <param name="Language">The page's language.</param>
/// <param name="CreatedAt">When it arrived.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record ContactRequestEmailDto(long Id, string Name, string Phone, string TopicText, string? Message, string Language, DateTimeOffset CreatedAt);

/// <summary>Receives contact-form messages and lets Super Admins work through them.</summary>
/// <remarks>Layer: Application.</remarks>
public interface IContactRequestService
{
    /// <summary>Stores a message from the public form. Anonymous.</summary>
    /// <param name="request">The message.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Whether it was stored.</returns>
    Task<ContactSubmitOutcome> SubmitAsync(SubmitContactRequest request, CancellationToken cancellationToken = default);

    /// <summary>Lists requests, newest first.</summary>
    /// <param name="query">Which ones.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A page of them.</returns>
    Task<ContactRequestListDto> ListAsync(ContactRequestQuery query, CancellationToken cancellationToken = default);

    /// <summary>Returns one request, marking a new one as read.</summary>
    /// <param name="id">The request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The request.</returns>
    Task<ContactRequestDto> GetAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>Changes a request's status and note.</summary>
    /// <param name="id">The request.</param>
    /// <param name="status">The new status.</param>
    /// <param name="adminNote">The note.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that completes when saved.</returns>
    Task UpdateAsync(long id, ContactRequestStatus status, string? adminNote, CancellationToken cancellationToken = default);

    /// <summary>Deletes a request for good.</summary>
    /// <param name="id">The request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that completes when deleted.</returns>
    Task DeleteAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>Counts the requests not opened yet.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The count.</returns>
    Task<int> GetUnreadCountAsync(CancellationToken cancellationToken = default);

    /// <summary>The newest request's id and the unread count. For the background worker; no user check.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The id (0 when none) and the count.</returns>
    Task<(long LatestId, int UnreadCount)> GetLatestSummaryAsync(CancellationToken cancellationToken = default);

    /// <summary>New, non-spam requests whose notification has not gone out. For the background worker.</summary>
    /// <param name="since">Only requests received since then, so turning e-mail on never floods the inbox with old ones.</param>
    /// <param name="take">How many.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The requests, oldest first.</returns>
    Task<IReadOnlyList<ContactRequestEmailDto>> GetPendingEmailsAsync(DateTimeOffset since, int take, CancellationToken cancellationToken = default);

    /// <summary>Records that a request's notification went out. For the background worker.</summary>
    /// <param name="id">The request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that completes when saved.</returns>
    Task MarkEmailedAsync(long id, CancellationToken cancellationToken = default);
}

/// <summary>The default <see cref="IContactRequestService"/>.</summary>
/// <remarks>
/// Layer: Application.
/// <para>
/// <b>Abuse.</b> The site host rate-limits the form in memory; that is forgotten whenever IIS recycles
/// the site, so the daily caps per phone and per address are counted here, in the database. A message
/// with many links is stored as spam - visible, never e-mailed - rather than dropped, in case it is
/// real.
/// </para>
/// </remarks>
/// <param name="unitOfWork">Data access.</param>
/// <param name="currentUser">A Super Admin, for the admin methods.</param>
/// <param name="clock">Stamps requests.</param>
/// <param name="localizer">Names things in messages.</param>
/// <param name="validator">Validates submissions.</param>
/// <param name="options">The daily caps.</param>
/// <param name="events">Tells open dashboards the list changed.</param>
public sealed class ContactRequestService(
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IDateTimeProvider clock,
    ILocalizationService localizer,
    IValidator<SubmitContactRequest> validator,
    IOptions<SiteContactOptions> options,
    IDashboardEventPublisher events) : IContactRequestService
{
    private const int PreviewLength = 140;

    /// <inheritdoc />
    public async Task<ContactSubmitOutcome> SubmitAsync(SubmitContactRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        await validator.ValidateAndThrowLocalizedAsync(request, cancellationToken).ConfigureAwait(false);

        var now = clock.UtcNow;
        var digits = SiteTextRules.PhoneDigits(request.Phone);
        var ip = Truncate(request.IpAddress, ContactRequest.IpAddressMaxLength) ?? string.Empty;
        var repository = unitOfWork.Repository<ContactRequest, long>();
        var settings = options.Value;

        if (settings.LimitsEnabled)
        {
            var since = now.AddDays(-1);
            var byPhone = await repository.CountAsync(new SiteRowsSpecification<ContactRequest>(r => r.PhoneDigits == digits && r.CreatedAt >= since), cancellationToken).ConfigureAwait(false);
            var byIp = ip.Length == 0 ? 0 : await repository.CountAsync(new SiteRowsSpecification<ContactRequest>(r => r.IpAddress == ip && r.CreatedAt >= since), cancellationToken).ConfigureAwait(false);
            if (byPhone >= settings.PerPhonePerDay || byIp >= settings.PerIpPerDay)
            {
                return ContactSubmitOutcome.LimitReached;
            }
        }

        var message = SiteTextRules.CleanVisitorText(request.Message, keepLineBreaks: true);
        await repository.AddAsync(
            new ContactRequest
            {
                Name = SiteTextRules.CleanVisitorText(request.Name, keepLineBreaks: false),
                Phone = SiteTextRules.CleanVisitorText(request.Phone, keepLineBreaks: false),
                PhoneDigits = Truncate(digits, ContactRequest.PhoneDigitsMaxLength) ?? string.Empty,
                TopicText = SiteTextRules.CleanVisitorText(request.Topic, keepLineBreaks: false),
                Message = message.Length == 0 ? null : message,
                Language = request.Language == SiteCatalog.English ? SiteCatalog.English : SiteCatalog.Arabic,
                IpAddress = ip,
                UserAgent = Truncate(SiteTextRules.CleanVisitorText(request.UserAgent, keepLineBreaks: false), ContactRequest.UserAgentMaxLength),
                Status = SiteTextRules.LinkCount(message) > settings.MaxLinks ? ContactRequestStatus.Spam : ContactRequestStatus.New,
                CreatedAt = now,
            },
            cancellationToken).ConfigureAwait(false);

        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return ContactSubmitOutcome.Accepted;
    }

    /// <inheritdoc />
    public async Task<ContactRequestListDto> ListAsync(ContactRequestQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        AdminRules.EnsureSuperAdmin(currentUser);

        var take = Math.Clamp(query.Take, 1, ContactRequestQuery.MaxTake);
        var repository = unitOfWork.Repository<ContactRequest, long>();
        var rows = await repository
            .ListAsync(
                new ContactRequestListSpecification(query.Status, query.Search, take + 1),
                r => new ContactRequestSummaryDto(r.Id, r.Name, r.Phone, r.TopicText, r.Message, r.Language, r.Status, r.CreatedAt),
                cancellationToken)
            .ConfigureAwait(false);

        var counts = (await repository
                .GroupAsync(new SiteRowsSpecification<ContactRequest>(), r => r.Status, (status, group) => new { Status = status, Count = group.Count() }, cancellationToken)
                .ConfigureAwait(false))
            .ToDictionary(row => row.Status, row => row.Count);

        return new ContactRequestListDto(
            [.. rows.Take(take).Select(r => r with { Preview = r.Preview is { Length: > PreviewLength } preview ? preview[..PreviewLength] + "…" : r.Preview })],
            rows.Count > take,
            counts);
    }

    /// <inheritdoc />
    public async Task<ContactRequestDto> GetAsync(long id, CancellationToken cancellationToken = default)
    {
        AdminRules.EnsureSuperAdmin(currentUser);

        var request = await unitOfWork.Repository<ContactRequest, long>()
                          .FirstOrDefaultAsync(new SiteRowsSpecification<ContactRequest>(r => r.Id == id, track: true), cancellationToken)
                          .ConfigureAwait(false)
                      ?? throw NotFoundException.For(localizer.GetString(ResourceKeys.Site.FieldContactRequest), id);

        if (request.Status == ContactRequestStatus.New)
        {
            request.Status = ContactRequestStatus.Read;
            await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            await PublishChangedAsync(cancellationToken).ConfigureAwait(false);
        }

        return new ContactRequestDto(
            request.Id, request.Name, request.Phone, request.PhoneDigits, request.TopicText, request.Message, request.Language, request.IpAddress, request.UserAgent,
            request.Status, request.AdminNote, request.HandledAt, request.EmailSentAt, request.CreatedAt);
    }

    /// <inheritdoc />
    public async Task UpdateAsync(long id, ContactRequestStatus status, string? adminNote, CancellationToken cancellationToken = default)
    {
        AdminRules.EnsureSuperAdmin(currentUser);

        if (!Enum.IsDefined(status))
        {
            throw new Exceptions.ValidationException(nameof(status), localizer.GetString(ResourceKeys.Validation.Required, localizer.GetString(ResourceKeys.Site.FieldValue)));
        }

        var note = SiteTextRules.CleanOptional(adminNote);
        if (note is { Length: > ContactRequest.NoteMaxLength })
        {
            throw new Exceptions.ValidationException(nameof(adminNote), localizer.GetString(ResourceKeys.Validation.MaxLength, localizer.GetString(ResourceKeys.Site.FieldNote), ContactRequest.NoteMaxLength));
        }

        var request = await unitOfWork.Repository<ContactRequest, long>()
                          .FirstOrDefaultAsync(new SiteRowsSpecification<ContactRequest>(r => r.Id == id, track: true), cancellationToken)
                          .ConfigureAwait(false)
                      ?? throw NotFoundException.For(localizer.GetString(ResourceKeys.Site.FieldContactRequest), id);

        request.Status = status;
        request.AdminNote = note;
        request.HandledAt = clock.UtcNow;
        request.HandledBy = currentUser.UserId;
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await PublishChangedAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task DeleteAsync(long id, CancellationToken cancellationToken = default)
    {
        AdminRules.EnsureSuperAdmin(currentUser);

        var repository = unitOfWork.Repository<ContactRequest, long>();
        var request = await repository.FirstOrDefaultAsync(new SiteRowsSpecification<ContactRequest>(r => r.Id == id, track: true), cancellationToken).ConfigureAwait(false)
                      ?? throw NotFoundException.For(localizer.GetString(ResourceKeys.Site.FieldContactRequest), id);
        repository.Remove(request);
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await PublishChangedAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<int> GetUnreadCountAsync(CancellationToken cancellationToken = default)
    {
        AdminRules.EnsureSuperAdmin(currentUser);
        return await CountUnreadAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<(long LatestId, int UnreadCount)> GetLatestSummaryAsync(CancellationToken cancellationToken = default)
    {
        var latest = await unitOfWork.Repository<ContactRequest, long>()
            .ListAsync(new SiteNewestSpecification<ContactRequest>(r => r.Id, 1), r => r.Id, cancellationToken)
            .ConfigureAwait(false);
        return (latest.Count == 0 ? 0 : latest[0], await CountUnreadAsync(cancellationToken).ConfigureAwait(false));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ContactRequestEmailDto>> GetPendingEmailsAsync(DateTimeOffset since, int take, CancellationToken cancellationToken = default) =>
        await unitOfWork.Repository<ContactRequest, long>()
            .ListAsync(
                new ContactRequestPendingEmailSpecification(since, Math.Clamp(take, 1, 100)),
                r => new ContactRequestEmailDto(r.Id, r.Name, r.Phone, r.TopicText, r.Message, r.Language, r.CreatedAt),
                cancellationToken)
            .ConfigureAwait(false);

    /// <inheritdoc />
    public async Task MarkEmailedAsync(long id, CancellationToken cancellationToken = default)
    {
        var request = await unitOfWork.Repository<ContactRequest, long>()
            .FirstOrDefaultAsync(new SiteRowsSpecification<ContactRequest>(r => r.Id == id, track: true), cancellationToken)
            .ConfigureAwait(false);
        if (request is not null)
        {
            request.EmailSentAt = clock.UtcNow;
            await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    private static string? Truncate(string? value, int max) => value is null ? null : value.Length <= max ? value : value[..max];

    private Task<int> CountUnreadAsync(CancellationToken cancellationToken) =>
        unitOfWork.Repository<ContactRequest, long>().CountAsync(new SiteRowsSpecification<ContactRequest>(r => r.Status == ContactRequestStatus.New), cancellationToken);

    private async Task PublishChangedAsync(CancellationToken cancellationToken)
    {
        var (latestId, unread) = await GetLatestSummaryAsync(cancellationToken).ConfigureAwait(false);
        events.Publish(new ContactRequestsChangedEvent(clock.UtcNow, latestId, unread));
    }
}

/// <summary>Contact requests for the dashboard list: one status (or all but spam), a search, newest first.</summary>
/// <remarks>Layer: Application.</remarks>
public sealed class ContactRequestListSpecification : BaseSpecification<ContactRequest>
{
    /// <summary>Builds the specification.</summary>
    /// <param name="status">One status, or null for all but spam.</param>
    /// <param name="search">Text to find, or null.</param>
    /// <param name="take">How many.</param>
    public ContactRequestListSpecification(ContactRequestStatus? status, string? search, int take)
    {
        if (status is { } wanted)
        {
            AddCriteria(r => r.Status == wanted);
        }
        else
        {
            AddCriteria(r => r.Status != ContactRequestStatus.Spam);
        }

        var text = search?.Trim();
        if (!string.IsNullOrEmpty(text))
        {
            AddCriteria(r => r.Name.Contains(text) || r.Phone.Contains(text) || r.TopicText.Contains(text) || (r.Message != null && r.Message.Contains(text)));
        }

        AddOrderBy(r => r.Id, descending: true);
        ApplyPaging(0, take);
    }
}

/// <summary>New, non-spam requests not e-mailed yet, oldest first.</summary>
/// <remarks>Layer: Application.</remarks>
public sealed class ContactRequestPendingEmailSpecification : BaseSpecification<ContactRequest>
{
    /// <summary>Builds the specification.</summary>
    /// <param name="since">The oldest arrival considered.</param>
    /// <param name="take">How many.</param>
    public ContactRequestPendingEmailSpecification(DateTimeOffset since, int take)
        : base(r => r.Status == ContactRequestStatus.New && r.EmailSentAt == null && r.CreatedAt >= since)
    {
        AddOrderBy(r => r.Id);
        ApplyPaging(0, take);
    }
}

/// <summary>Validates a contact-form message.</summary>
/// <remarks>Layer: Application. Messages come back in the page's language: the site sets the culture from the URL.</remarks>
public sealed class SubmitContactRequestValidator : AbstractValidator<SubmitContactRequest>
{
    /// <summary>Builds the rules.</summary>
    /// <param name="localizer">Resolves messages in the visitor's language.</param>
    public SubmitContactRequestValidator(ILocalizationService localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);

        RuleFor(request => request.Name)
            .Must(name => SiteTextRules.CleanVisitorText(name, keepLineBreaks: false).Length >= 2)
            .WithMessage(_ => localizer.GetString(ResourceKeys.Validation.MinLength, localizer.GetString(ResourceKeys.Fields.Name), 2))
            .Must(name => SiteTextRules.CleanVisitorText(name, keepLineBreaks: false).Length <= ContactRequest.NameMaxLength)
            .WithMessage(_ => localizer.GetString(ResourceKeys.Validation.MaxLength, localizer.GetString(ResourceKeys.Fields.Name), ContactRequest.NameMaxLength));
        RuleFor(request => request.Phone)
            .Must(SiteTextRules.IsPhone)
            .WithMessage(_ => localizer.GetString(ResourceKeys.Site.InvalidPhone, localizer.GetString(ResourceKeys.Site.FieldPhone)));
        RuleFor(request => request.Topic).Required(localizer, ResourceKeys.Site.FieldTopic, ContactRequest.TopicMaxLength);
        RuleFor(request => request.Message).Optional(localizer, ResourceKeys.Site.FieldMessage, ContactRequest.MessageMaxLength);
    }
}
