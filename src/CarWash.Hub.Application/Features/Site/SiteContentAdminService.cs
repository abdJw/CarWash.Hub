using System.Security.Cryptography;
using CarWash.Hub.Application.Abstractions.Persistence;
using CarWash.Hub.Application.Abstractions.Services;
using CarWash.Hub.Application.Common.Constants;
using CarWash.Hub.Application.Common.Validation;
using CarWash.Hub.Application.Exceptions;
using CarWash.Hub.Application.Features.Admin;
using CarWash.Hub.Application.Features.Site.Catalog;
using CarWash.Hub.Domain.Entities.Site;
using CarWash.Hub.Domain.Enums;
using FluentValidation;

namespace CarWash.Hub.Application.Features.Site;

/// <summary>Everything the content editor shows: each section's texts and lists, the settings and the images.</summary>
/// <param name="Sections">The sections, in page order.</param>
/// <param name="Settings">The contact details and page wording.</param>
/// <param name="Images">The image slots.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteEditorDto(IReadOnlyList<SiteEditorSectionDto> Sections, SiteSettingsDto Settings, IReadOnlyList<SiteImageDto> Images);

/// <summary>One section in the content editor.</summary>
/// <param name="Key">The section.</param>
/// <param name="Label">English name.</param>
/// <param name="LabelAr">Arabic name.</param>
/// <param name="CanHide">Whether it may be hidden.</param>
/// <param name="IsVisible">Whether it is shown.</param>
/// <param name="RowVersion">The version a visibility change starts from; empty when no row exists yet.</param>
/// <param name="Texts">Its texts, in page order.</param>
/// <param name="Lists">Its lists, in page order.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteEditorSectionDto(string Key, string Label, string LabelAr, bool CanHide, bool IsVisible, string RowVersion, IReadOnlyList<SiteTextDto> Texts, IReadOnlyList<SiteListDto> Lists);

/// <summary>One text in the content editor.</summary>
/// <param name="Key">The key.</param>
/// <param name="Kind">Line or paragraph.</param>
/// <param name="MaxLength">The longest value accepted.</param>
/// <param name="Label">English label.</param>
/// <param name="LabelAr">Arabic label.</param>
/// <param name="Value">English value.</param>
/// <param name="ValueAr">Arabic value.</param>
/// <param name="RowVersion">The version an edit starts from; empty when no row exists yet.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteTextDto(string Key, SiteTextKind Kind, int MaxLength, string Label, string LabelAr, string Value, string ValueAr, string RowVersion);

/// <summary>One list in the content editor.</summary>
/// <param name="Definition">What the list holds.</param>
/// <param name="Items">Its entries, hidden ones included, in order.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteListDto(SiteListDefinition Definition, IReadOnlyList<SiteListItemDto> Items);

/// <summary>One list entry in the content editor.</summary>
/// <param name="Id">The entry.</param>
/// <param name="ParentId">Its parent, for a child.</param>
/// <param name="Title">English title.</param>
/// <param name="TitleAr">Arabic title.</param>
/// <param name="Subtitle">English subtitle.</param>
/// <param name="SubtitleAr">Arabic subtitle.</param>
/// <param name="Detail">English detail.</param>
/// <param name="DetailAr">Arabic detail.</param>
/// <param name="Value">Value.</param>
/// <param name="Number">Number.</param>
/// <param name="Status">Route status.</param>
/// <param name="Flag">Flag.</param>
/// <param name="SortOrder">Position.</param>
/// <param name="IsVisible">Whether it is shown.</param>
/// <param name="RowVersion">The version an edit starts from.</param>
/// <param name="Children">Its children.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteListItemDto(
    Guid Id, Guid? ParentId, string Title, string TitleAr, string? Subtitle, string? SubtitleAr, string? Detail, string? DetailAr,
    string? Value, decimal? Number, SiteItemStatus? Status, bool Flag, int SortOrder, bool IsVisible, string RowVersion, IReadOnlyList<SiteListItemDto> Children);

/// <summary>The contact details and page wording, for editing.</summary>
/// <param name="PhoneE164">Phone, international form.</param>
/// <param name="PhoneDisplay">Phone as written locally.</param>
/// <param name="PhoneDisplayIntl">Phone as written internationally.</param>
/// <param name="Email">E-mail.</param>
/// <param name="FacebookUrl">Facebook page.</param>
/// <param name="MetaTitle">English page title.</param>
/// <param name="MetaTitleAr">Arabic page title.</param>
/// <param name="MetaDescription">English page description.</param>
/// <param name="MetaDescriptionAr">Arabic page description.</param>
/// <param name="RowVersion">The version an edit starts from; empty when no row exists yet.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteSettingsDto(
    string PhoneE164, string PhoneDisplay, string PhoneDisplayIntl, string Email, string FacebookUrl,
    string MetaTitle, string MetaTitleAr, string MetaDescription, string MetaDescriptionAr, string RowVersion);

/// <summary>An image slot, for editing.</summary>
/// <param name="Slot">The slot.</param>
/// <param name="Label">English name.</param>
/// <param name="LabelAr">Arabic name.</param>
/// <param name="AltTextKey">The text key of its description, if any.</param>
/// <param name="MediaId">The picture in it, if any.</param>
/// <param name="ContentType">Its type.</param>
/// <param name="Width">Its width.</param>
/// <param name="Height">Its height.</param>
/// <param name="Length">Its size in bytes.</param>
/// <param name="FileName">The uploaded file's name.</param>
/// <param name="RowVersion">The version a replacement starts from; empty when empty.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteImageDto(string Slot, string Label, string LabelAr, string? AltTextKey, Guid? MediaId, string? ContentType, int Width, int Height, int Length, string? FileName, string RowVersion);

/// <summary>A picture's bytes.</summary>
/// <param name="ContentType">Its type.</param>
/// <param name="Data">Its bytes.</param>
/// <param name="Sha256">Its SHA-256, for an ETag.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteMediaFile(string ContentType, byte[] Data, byte[] Sha256);

/// <summary>A change to one text.</summary>
/// <param name="Key">The key.</param>
/// <param name="Value">English.</param>
/// <param name="ValueAr">Arabic.</param>
/// <param name="RowVersion">The version the edit started from; empty for a key with no row yet.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteTextChange(string Key, string Value, string ValueAr, string? RowVersion);

/// <summary>Several texts saved together - usually one section's.</summary>
/// <remarks>Layer: Application.</remarks>
public sealed record SaveSiteTextsRequest
{
    /// <summary>Gets the changes.</summary>
    public IReadOnlyList<SiteTextChange> Texts { get; init; } = [];
}

/// <summary>A list entry to create (no id) or update.</summary>
/// <remarks>Layer: Application. Fields the list does not use are ignored.</remarks>
public sealed record SaveSiteListItemRequest
{
    /// <summary>Gets the entry to update; null to create one.</summary>
    public Guid? Id { get; init; }

    /// <summary>Gets the list.</summary>
    public string ListKey { get; init; } = string.Empty;

    /// <summary>Gets the parent, for a child entry.</summary>
    public Guid? ParentId { get; init; }

    /// <summary>Gets the English title.</summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>Gets the Arabic title.</summary>
    public string TitleAr { get; init; } = string.Empty;

    /// <summary>Gets the English subtitle.</summary>
    public string? Subtitle { get; init; }

    /// <summary>Gets the Arabic subtitle.</summary>
    public string? SubtitleAr { get; init; }

    /// <summary>Gets the English detail.</summary>
    public string? Detail { get; init; }

    /// <summary>Gets the Arabic detail.</summary>
    public string? DetailAr { get; init; }

    /// <summary>Gets the value.</summary>
    public string? Value { get; init; }

    /// <summary>Gets the number.</summary>
    public decimal? Number { get; init; }

    /// <summary>Gets the route status.</summary>
    public SiteItemStatus? Status { get; init; }

    /// <summary>Gets the flag.</summary>
    public bool Flag { get; init; }

    /// <summary>Gets a value indicating whether it is shown.</summary>
    public bool IsVisible { get; init; } = true;

    /// <summary>Gets the version the edit started from; required for an update.</summary>
    public string? RowVersion { get; init; }
}

/// <summary>The contact details and page wording to save.</summary>
/// <remarks>Layer: Application.</remarks>
public sealed record SaveSiteSettingsRequest
{
    /// <summary>Gets the phone in international form, for example <c>+962790383666</c>.</summary>
    public string PhoneE164 { get; init; } = string.Empty;

    /// <summary>Gets the phone as written locally.</summary>
    public string PhoneDisplay { get; init; } = string.Empty;

    /// <summary>Gets the phone as written internationally.</summary>
    public string PhoneDisplayIntl { get; init; } = string.Empty;

    /// <summary>Gets the e-mail address.</summary>
    public string Email { get; init; } = string.Empty;

    /// <summary>Gets the Facebook page link.</summary>
    public string FacebookUrl { get; init; } = string.Empty;

    /// <summary>Gets the English page title.</summary>
    public string MetaTitle { get; init; } = string.Empty;

    /// <summary>Gets the Arabic page title.</summary>
    public string MetaTitleAr { get; init; } = string.Empty;

    /// <summary>Gets the English page description.</summary>
    public string MetaDescription { get; init; } = string.Empty;

    /// <summary>Gets the Arabic page description.</summary>
    public string MetaDescriptionAr { get; init; } = string.Empty;

    /// <summary>Gets the version the edit started from; empty when no row exists yet.</summary>
    public string? RowVersion { get; init; }
}

/// <summary>A picture to put in an image slot.</summary>
/// <remarks>Layer: Application.</remarks>
public sealed record UploadSiteImageRequest
{
    /// <summary>Gets the slot.</summary>
    public string Slot { get; init; } = string.Empty;

    /// <summary>Gets the uploaded file's name, for reference only.</summary>
    public string? FileName { get; init; }

    /// <summary>Gets the file's bytes.</summary>
    public byte[] Data { get; init; } = [];

    /// <summary>Gets the version the slot was shown at; empty when it was empty.</summary>
    public string? RowVersion { get; init; }
}

/// <summary>Edits the public site's draft: texts, lists, sections, settings and images.</summary>
/// <remarks>Layer: Application. Super Admins only. Nothing reaches the public site until it is published.</remarks>
public interface ISiteContentAdminService
{
    /// <summary>Returns everything the content editor shows.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The editor's content.</returns>
    Task<SiteEditorDto> GetEditorAsync(CancellationToken cancellationToken = default);

    /// <summary>Saves several texts at once.</summary>
    /// <param name="request">The changes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that completes when saved.</returns>
    Task SaveTextsAsync(SaveSiteTextsRequest request, CancellationToken cancellationToken = default);

    /// <summary>Shows or hides a section.</summary>
    /// <param name="key">The section.</param>
    /// <param name="isVisible">Whether to show it.</param>
    /// <param name="rowVersion">The version the change started from.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that completes when saved.</returns>
    Task SetSectionVisibilityAsync(string key, bool isVisible, string? rowVersion, CancellationToken cancellationToken = default);

    /// <summary>Creates or updates a list entry.</summary>
    /// <param name="request">The entry.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The entry's id.</returns>
    Task<Guid> SaveListItemAsync(SaveSiteListItemRequest request, CancellationToken cancellationToken = default);

    /// <summary>Deletes a list entry and its children.</summary>
    /// <param name="id">The entry.</param>
    /// <param name="rowVersion">The version the change started from.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that completes when deleted.</returns>
    Task DeleteListItemAsync(Guid id, string? rowVersion, CancellationToken cancellationToken = default);

    /// <summary>Moves a list entry one place up or down.</summary>
    /// <param name="id">The entry.</param>
    /// <param name="up">True to move it earlier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that completes when moved.</returns>
    Task MoveListItemAsync(Guid id, bool up, CancellationToken cancellationToken = default);

    /// <summary>Saves the contact details and page wording.</summary>
    /// <param name="request">The settings.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that completes when saved.</returns>
    Task SaveSettingsAsync(SaveSiteSettingsRequest request, CancellationToken cancellationToken = default);

    /// <summary>Checks, cleans and stores a picture, and puts it in a slot.</summary>
    /// <param name="request">The picture.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The stored picture's id.</returns>
    Task<Guid> UploadImageAsync(UploadSiteImageRequest request, CancellationToken cancellationToken = default);

    /// <summary>Returns a stored picture, for the editor's thumbnails.</summary>
    /// <param name="mediaId">The picture.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The picture, or null.</returns>
    Task<SiteMediaFile?> GetMediaAsync(Guid mediaId, CancellationToken cancellationToken = default);
}

/// <summary>The default <see cref="ISiteContentAdminService"/>.</summary>
/// <remarks>
/// Layer: Application. A text key or list key must exist in <see cref="SiteCatalog"/>: the design has
/// no place to show anything else. Lists keep the length the layout needs.
/// </remarks>
/// <param name="unitOfWork">Data access.</param>
/// <param name="currentUser">Must be a Super Admin.</param>
/// <param name="clock">Stamps uploads.</param>
/// <param name="localizer">Resolves messages.</param>
/// <param name="textsValidator">Validates text changes.</param>
/// <param name="itemValidator">Validates list entries.</param>
/// <param name="settingsValidator">Validates settings.</param>
public sealed class SiteContentAdminService(
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IDateTimeProvider clock,
    ILocalizationService localizer,
    IValidator<SaveSiteTextsRequest> textsValidator,
    IValidator<SaveSiteListItemRequest> itemValidator,
    IValidator<SaveSiteSettingsRequest> settingsValidator) : ISiteContentAdminService
{
    /// <inheritdoc />
    public async Task<SiteEditorDto> GetEditorAsync(CancellationToken cancellationToken = default)
    {
        AdminRules.EnsureSuperAdmin(currentUser);

        var sections = (await unitOfWork.Repository<SiteSection, Guid>().ListAsync(new SiteRowsSpecification<SiteSection>(), cancellationToken).ConfigureAwait(false))
            .ToDictionary(s => s.Key, StringComparer.Ordinal);
        var texts = (await unitOfWork.Repository<SiteText, Guid>().ListAsync(new SiteRowsSpecification<SiteText>(), cancellationToken).ConfigureAwait(false))
            .ToDictionary(t => t.Key, StringComparer.Ordinal);
        var items = await unitOfWork.Repository<SiteListItem, Guid>().ListAsync(new SiteRowsSpecification<SiteListItem>(), cancellationToken).ConfigureAwait(false);
        var settings = (await unitOfWork.Repository<SiteSettings, Guid>().ListAsync(new SiteRowsSpecification<SiteSettings>(), cancellationToken).ConfigureAwait(false)).FirstOrDefault();
        var images = (await unitOfWork.Repository<SiteImage, Guid>().ListAsync(new SiteRowsSpecification<SiteImage>(), cancellationToken).ConfigureAwait(false))
            .ToDictionary(i => i.Slot, StringComparer.Ordinal);
        var mediaIds = images.Values.Select(i => i.MediaId).Distinct().ToList();
        var media = mediaIds.Count == 0
            ? []
            : (await unitOfWork.Repository<SiteMedia, Guid>()
                .ListAsync(
                    new SiteRowsSpecification<SiteMedia>(m => mediaIds.Contains(m.Id)),
                    m => new { m.Id, m.ContentType, m.Width, m.Height, m.Length, m.FileName },
                    cancellationToken)
                .ConfigureAwait(false)).ToDictionary(m => m.Id);

        var children = items.Where(i => i.ParentId is not null).ToLookup(i => i.ParentId!.Value);
        SiteListItemDto ItemDto(SiteListItem item) => new(
            item.Id, item.ParentId, item.Title, item.TitleAr, item.Subtitle, item.SubtitleAr, item.Detail, item.DetailAr, item.Value, item.Number,
            item.Status, item.Flag, item.SortOrder, item.IsVisible, AdminRules.Token(item.RowVersion),
            [.. children[item.Id].OrderBy(c => c.SortOrder).ThenBy(c => c.Id).Select(ItemDto)]);

        var topItems = items.Where(i => i.ParentId is null).ToLookup(i => i.ListKey, StringComparer.Ordinal);
        var editorSections = SiteCatalog.Sections.Select(section =>
        {
            var row = sections.GetValueOrDefault(section.Key);
            var sectionTexts = SiteCatalog.Texts.Where(t => t.Section == section.Key).Select(entry =>
            {
                var text = texts.GetValueOrDefault(entry.Key);
                return new SiteTextDto(entry.Key, entry.Kind, entry.MaxLength, entry.Label, entry.LabelAr, text?.Value ?? entry.Default, text?.ValueAr ?? entry.DefaultAr, text is null ? string.Empty : AdminRules.Token(text.RowVersion));
            });
            var sectionLists = SiteCatalog.Lists.Where(l => l.Section == section.Key).Select(definition =>
                new SiteListDto(definition, [.. topItems[definition.Key].OrderBy(i => i.SortOrder).ThenBy(i => i.Id).Select(ItemDto)]));

            return new SiteEditorSectionDto(
                section.Key, section.Label, section.LabelAr, section.CanHide, row?.IsVisible ?? true, row is null ? string.Empty : AdminRules.Token(row.RowVersion),
                [.. sectionTexts], [.. sectionLists]);
        });

        var seed = SiteCatalog.Settings;
        var settingsDto = settings is null
            ? new SiteSettingsDto(seed.PhoneE164, seed.PhoneDisplay, seed.PhoneDisplayIntl, seed.Email, seed.FacebookUrl, seed.MetaTitle, seed.MetaTitleAr, seed.MetaDescription, seed.MetaDescriptionAr, string.Empty)
            : new SiteSettingsDto(settings.PhoneE164, settings.PhoneDisplay, settings.PhoneDisplayIntl, settings.Email, settings.FacebookUrl, settings.MetaTitle, settings.MetaTitleAr, settings.MetaDescription, settings.MetaDescriptionAr, AdminRules.Token(settings.RowVersion));

        var imageDtos = SiteCatalog.ImageSlots.Select(slot =>
        {
            var image = images.GetValueOrDefault(slot.Slot);
            var info = image is null ? null : media.GetValueOrDefault(image.MediaId);
            return new SiteImageDto(
                slot.Slot, slot.Label, slot.LabelAr, slot.AltTextKey, image?.MediaId, info?.ContentType, info?.Width ?? 0, info?.Height ?? 0, info?.Length ?? 0, info?.FileName,
                image is null ? string.Empty : AdminRules.Token(image.RowVersion));
        });

        return new SiteEditorDto([.. editorSections], settingsDto, [.. imageDtos]);
    }

    /// <inheritdoc />
    public async Task SaveTextsAsync(SaveSiteTextsRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        AdminRules.EnsureSuperAdmin(currentUser);
        await textsValidator.ValidateAndThrowLocalizedAsync(request, cancellationToken).ConfigureAwait(false);

        var keys = request.Texts.Select(t => t.Key).ToList();
        var repository = unitOfWork.Repository<SiteText, Guid>();
        var rows = (await repository.ListAsync(new SiteRowsSpecification<SiteText>(t => keys.Contains(t.Key), track: true, includeDeleted: true), cancellationToken).ConfigureAwait(false))
            .ToDictionary(t => t.Key, StringComparer.Ordinal);

        foreach (var change in request.Texts)
        {
            if (rows.TryGetValue(change.Key, out var row))
            {
                AdminRules.EnsureUnchanged(row.RowVersion, change.RowVersion);
                row.IsDeleted = false;
            }
            else
            {
                row = new SiteText { Id = Guid.CreateVersion7(), Key = change.Key };
                await repository.AddAsync(row, cancellationToken).ConfigureAwait(false);
            }

            row.Value = SiteTextRules.Clean(change.Value);
            row.ValueAr = SiteTextRules.Clean(change.ValueAr);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task SetSectionVisibilityAsync(string key, bool isVisible, string? rowVersion, CancellationToken cancellationToken = default)
    {
        AdminRules.EnsureSuperAdmin(currentUser);

        if (SiteCatalog.FindSection(key) is not { CanHide: true })
        {
            throw NotFoundException.For(localizer.GetString(ResourceKeys.Site.FieldSection), key);
        }

        var repository = unitOfWork.Repository<SiteSection, Guid>();
        var row = await repository.FirstOrDefaultAsync(new SiteRowsSpecification<SiteSection>(s => s.Key == key, track: true), cancellationToken).ConfigureAwait(false);
        if (row is null)
        {
            row = new SiteSection { Id = Guid.CreateVersion7(), Key = key };
            await repository.AddAsync(row, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            AdminRules.EnsureUnchanged(row.RowVersion, rowVersion);
        }

        row.IsVisible = isVisible;
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<Guid> SaveListItemAsync(SaveSiteListItemRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        AdminRules.EnsureSuperAdmin(currentUser);
        await itemValidator.ValidateAndThrowLocalizedAsync(request, cancellationToken).ConfigureAwait(false);

        var definition = SiteCatalog.FindList(request.ListKey)!;
        var repository = unitOfWork.Repository<SiteListItem, Guid>();
        var siblings = await repository
            .ListAsync(new SiteRowsSpecification<SiteListItem>(i => i.ListKey == request.ListKey && i.ParentId == request.ParentId, track: true), cancellationToken)
            .ConfigureAwait(false);

        SiteListItem item;
        if (request.Id is { } id)
        {
            item = siblings.FirstOrDefault(i => i.Id == id)
                   ?? throw NotFoundException.For(localizer.GetString(ResourceKeys.Site.FieldListItem), id);
            AdminRules.EnsureUnchanged(item.RowVersion, request.RowVersion);
        }
        else
        {
            if (request.ParentId is { } parentId)
            {
                var parent = await repository.GetByIdAsync(parentId, cancellationToken).ConfigureAwait(false);
                if (parent is null || parent.ListKey != request.ListKey || parent.ParentId is not null || definition.MaxChildren == 0)
                {
                    throw NotFoundException.For(localizer.GetString(ResourceKeys.Site.FieldListItem), parentId);
                }

                if (siblings.Count >= definition.MaxChildren)
                {
                    throw new BusinessRuleException(ResourceKeys.Site.ChildrenFull, definition.MaxChildren);
                }
            }
            else if (siblings.Count >= definition.MaxItems)
            {
                throw new BusinessRuleException(ResourceKeys.Site.ListFull, definition.MaxItems);
            }

            item = new SiteListItem
            {
                Id = Guid.CreateVersion7(),
                ListKey = request.ListKey,
                ParentId = request.ParentId,
                SortOrder = siblings.Count == 0 ? 10 : siblings.Max(i => i.SortOrder) + 10,
            };
            await repository.AddAsync(item, cancellationToken).ConfigureAwait(false);
        }

        // Hiding an entry must leave the layout the entries it needs.
        if (request.ParentId is null && !request.IsVisible && item.IsVisible)
        {
            var visibleAfter = siblings.Count(i => i.IsVisible && i.Id != item.Id);
            if (visibleAfter < definition.MinItems)
            {
                throw new BusinessRuleException(ResourceKeys.Site.ListMinimum, definition.MinItems);
            }
        }

        item.Title = SiteTextRules.Clean(request.Title);
        item.TitleAr = SiteTextRules.Clean(request.TitleAr);
        var isChild = request.ParentId is not null;
        item.Subtitle = !isChild && definition.Uses(SiteListField.Subtitle) ? SiteTextRules.CleanOptional(request.Subtitle) : null;
        item.SubtitleAr = !isChild && definition.Uses(SiteListField.Subtitle) ? SiteTextRules.CleanOptional(request.SubtitleAr) : null;
        item.Detail = !isChild && definition.Uses(SiteListField.Detail) ? SiteTextRules.CleanOptional(request.Detail) : null;
        item.DetailAr = !isChild && definition.Uses(SiteListField.Detail) ? SiteTextRules.CleanOptional(request.DetailAr) : null;
        item.Value = !isChild && definition.Uses(SiteListField.Value) ? SiteTextRules.CleanOptional(request.Value) : null;
        item.Number = !isChild && definition.Uses(SiteListField.Number) ? request.Number : null;
        item.Status = !isChild && definition.Uses(SiteListField.Status) ? request.Status : null;
        item.Flag = !isChild && definition.Uses(SiteListField.Flag) && request.Flag;
        item.IsVisible = request.IsVisible;

        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return item.Id;
    }

    /// <inheritdoc />
    public async Task DeleteListItemAsync(Guid id, string? rowVersion, CancellationToken cancellationToken = default)
    {
        AdminRules.EnsureSuperAdmin(currentUser);

        var repository = unitOfWork.Repository<SiteListItem, Guid>();
        var item = await repository.FirstOrDefaultAsync(new SiteRowsSpecification<SiteListItem>(i => i.Id == id, track: true), cancellationToken).ConfigureAwait(false)
                   ?? throw NotFoundException.For(localizer.GetString(ResourceKeys.Site.FieldListItem), id);
        AdminRules.EnsureUnchanged(item.RowVersion, rowVersion);

        var definition = SiteCatalog.FindList(item.ListKey);
        if (item.ParentId is null && item.IsVisible && definition is not null)
        {
            var visibleAfter = await repository
                .CountAsync(new SiteRowsSpecification<SiteListItem>(i => i.ListKey == item.ListKey && i.ParentId == null && i.IsVisible && i.Id != id), cancellationToken)
                .ConfigureAwait(false);
            if (visibleAfter < definition.MinItems)
            {
                throw new BusinessRuleException(ResourceKeys.Site.ListMinimum, definition.MinItems);
            }
        }

        // Children first: the parent is only flagged deleted, and its children must not outlive it.
        var children = await repository.ListAsync(new SiteRowsSpecification<SiteListItem>(i => i.ParentId == id, track: true), cancellationToken).ConfigureAwait(false);
        repository.RemoveRange(children);
        repository.Remove(item);
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task MoveListItemAsync(Guid id, bool up, CancellationToken cancellationToken = default)
    {
        AdminRules.EnsureSuperAdmin(currentUser);

        var repository = unitOfWork.Repository<SiteListItem, Guid>();
        var item = await repository.GetByIdAsync(id, cancellationToken).ConfigureAwait(false)
                   ?? throw NotFoundException.For(localizer.GetString(ResourceKeys.Site.FieldListItem), id);
        var siblings = (await repository
                .ListAsync(new SiteRowsSpecification<SiteListItem>(i => i.ListKey == item.ListKey && i.ParentId == item.ParentId, track: true), cancellationToken)
                .ConfigureAwait(false))
            .OrderBy(i => i.SortOrder).ThenBy(i => i.Id).ToList();

        SiteOrdering.Move(siblings, id, up, i => i.Id, i => i.SortOrder, (i, order) => i.SortOrder = order);
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task SaveSettingsAsync(SaveSiteSettingsRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        AdminRules.EnsureSuperAdmin(currentUser);
        await settingsValidator.ValidateAndThrowLocalizedAsync(request, cancellationToken).ConfigureAwait(false);

        var repository = unitOfWork.Repository<SiteSettings, Guid>();
        var row = await repository.FirstOrDefaultAsync(new SiteRowsSpecification<SiteSettings>(track: true), cancellationToken).ConfigureAwait(false);
        if (row is null)
        {
            row = new SiteSettings { Id = Guid.CreateVersion7() };
            await repository.AddAsync(row, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            AdminRules.EnsureUnchanged(row.RowVersion, request.RowVersion);
        }

        row.PhoneE164 = request.PhoneE164.Trim();
        row.PhoneDisplay = SiteTextRules.Clean(request.PhoneDisplay);
        row.PhoneDisplayIntl = SiteTextRules.Clean(request.PhoneDisplayIntl);
        row.Email = request.Email.Trim();
        row.FacebookUrl = request.FacebookUrl.Trim();
        row.MetaTitle = SiteTextRules.Clean(request.MetaTitle);
        row.MetaTitleAr = SiteTextRules.Clean(request.MetaTitleAr);
        row.MetaDescription = SiteTextRules.Clean(request.MetaDescription);
        row.MetaDescriptionAr = SiteTextRules.Clean(request.MetaDescriptionAr);

        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<Guid> UploadImageAsync(UploadSiteImageRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        AdminRules.EnsureSuperAdmin(currentUser);

        if (SiteCatalog.FindImageSlot(request.Slot) is null)
        {
            throw NotFoundException.For(localizer.GetString(ResourceKeys.Site.FieldImageSlot), request.Slot);
        }

        var inspection = SiteImageInspector.Inspect(request.Data ?? []);
        if (inspection.Problem != SiteImageProblem.None)
        {
            var message = inspection.Problem switch
            {
                SiteImageProblem.TooLarge => localizer.GetString(ResourceKeys.Site.ImageTooLarge, SiteMedia.MaxBytes / (1024 * 1024)),
                SiteImageProblem.TooManyPixels => localizer.GetString(ResourceKeys.Site.ImageDimensions, SiteMedia.MaxDimension),
                SiteImageProblem.Rotated => localizer.GetString(ResourceKeys.Site.ImageRotated),
                SiteImageProblem.UnsupportedType => localizer.GetString(ResourceKeys.Site.ImageType),
                _ => localizer.GetString(ResourceKeys.Site.ImageUnreadable),
            };
            throw new Exceptions.ValidationException(nameof(UploadSiteImageRequest.Data), message);
        }

        var hash = SHA256.HashData(inspection.Data);
        var mediaRepository = unitOfWork.Repository<SiteMedia, Guid>();
        var existing = await mediaRepository.ListAsync(new SiteRowsSpecification<SiteMedia>(m => m.Sha256 == hash), m => m.Id, cancellationToken).ConfigureAwait(false);
        var mediaId = existing.Count > 0 ? existing[0] : Guid.CreateVersion7();
        if (existing.Count == 0)
        {
            await mediaRepository.AddAsync(
                new SiteMedia
                {
                    Id = mediaId,
                    Sha256 = hash,
                    ContentType = inspection.ContentType,
                    Width = inspection.Width,
                    Height = inspection.Height,
                    Length = inspection.Data.Length,
                    FileName = SiteTextRules.FileName(request.FileName),
                    Data = inspection.Data,
                    CreatedAt = clock.UtcNow,
                    CreatedBy = currentUser.UserId,
                },
                cancellationToken).ConfigureAwait(false);
        }

        var imageRepository = unitOfWork.Repository<SiteImage, Guid>();
        var slot = await imageRepository.FirstOrDefaultAsync(new SiteRowsSpecification<SiteImage>(i => i.Slot == request.Slot, track: true), cancellationToken).ConfigureAwait(false);
        if (slot is null)
        {
            await imageRepository.AddAsync(new SiteImage { Id = Guid.CreateVersion7(), Slot = request.Slot, MediaId = mediaId }, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            AdminRules.EnsureUnchanged(slot.RowVersion, request.RowVersion);
            slot.MediaId = mediaId;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return mediaId;
    }

    /// <inheritdoc />
    public async Task<SiteMediaFile?> GetMediaAsync(Guid mediaId, CancellationToken cancellationToken = default)
    {
        AdminRules.EnsureSuperAdmin(currentUser);
        return await SiteMediaReader.ReadAsync(unitOfWork, mediaId, cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>Reads a picture's bytes.</summary>
/// <remarks>Layer: Application.</remarks>
internal static class SiteMediaReader
{
    /// <summary>Reads one picture.</summary>
    /// <param name="unitOfWork">Data access.</param>
    /// <param name="mediaId">The picture.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The picture, or null.</returns>
    public static async Task<SiteMediaFile?> ReadAsync(IUnitOfWork unitOfWork, Guid mediaId, CancellationToken cancellationToken)
    {
        var rows = await unitOfWork.Repository<SiteMedia, Guid>()
            .ListAsync(new SiteRowsSpecification<SiteMedia>(m => m.Id == mediaId), m => new SiteMediaFile(m.ContentType, m.Data, m.Sha256), cancellationToken)
            .ConfigureAwait(false);
        return rows.Count > 0 ? rows[0] : null;
    }
}

/// <summary>Reorders siblings by swapping sort positions.</summary>
/// <remarks>Layer: Application.</remarks>
internal static class SiteOrdering
{
    /// <summary>Moves one entry a place up or down among its siblings, renumbering them in tens.</summary>
    /// <typeparam name="T">The entry type.</typeparam>
    /// <param name="ordered">The siblings, in order.</param>
    /// <param name="id">The entry to move.</param>
    /// <param name="up">True to move it earlier.</param>
    /// <param name="idOf">Reads an entry's id.</param>
    /// <param name="orderOf">Reads an entry's position.</param>
    /// <param name="setOrder">Writes an entry's position.</param>
    public static void Move<T>(List<T> ordered, Guid id, bool up, Func<T, Guid> idOf, Func<T, int> orderOf, Action<T, int> setOrder)
    {
        var index = ordered.FindIndex(e => idOf(e) == id);
        var target = up ? index - 1 : index + 1;
        if (index < 0 || target < 0 || target >= ordered.Count)
        {
            return;
        }

        (ordered[index], ordered[target]) = (ordered[target], ordered[index]);
        for (var i = 0; i < ordered.Count; i++)
        {
            var order = (i + 1) * 10;
            if (orderOf(ordered[i]) != order)
            {
                setOrder(ordered[i], order);
            }
        }
    }
}
