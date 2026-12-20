using System.Text.RegularExpressions;
using CarWash.Hub.Application.Abstractions.Persistence;
using CarWash.Hub.Application.Abstractions.Services;
using CarWash.Hub.Application.Common.Constants;
using CarWash.Hub.Application.Common.Validation;
using CarWash.Hub.Application.Exceptions;
using CarWash.Hub.Application.Features.Admin;
using CarWash.Hub.Application.Features.Site.Rendering;
using CarWash.Hub.Domain.Entities.Site;
using CarWash.Hub.Domain.Enums;
using FluentValidation;

namespace CarWash.Hub.Application.Features.Site;

/// <summary>A governorate as the admin pages show it.</summary>
/// <param name="Id">The governorate.</param>
/// <param name="Slug">Its identifier.</param>
/// <param name="Name">English name.</param>
/// <param name="NameAr">Arabic name.</param>
/// <param name="MapLabelX">Map label left, percent.</param>
/// <param name="MapLabelY">Map label top, percent.</param>
/// <param name="SortOrder">Position.</param>
/// <param name="IsVisible">Whether it is shown.</param>
/// <param name="LocationCount">Its locations (archived ones excluded).</param>
/// <param name="RowVersion">The version an edit starts from.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteGovernorateDto(Guid Id, string Slug, string Name, string NameAr, decimal MapLabelX, decimal MapLabelY, int SortOrder, bool IsVisible, int LocationCount, string RowVersion);

/// <summary>A location as the admin pages show it.</summary>
/// <param name="Id">The location.</param>
/// <param name="GovernorateId">Its governorate.</param>
/// <param name="Name">English name.</param>
/// <param name="NameAr">Arabic name.</param>
/// <param name="Area">English area.</param>
/// <param name="AreaAr">Arabic area.</param>
/// <param name="Status">Open, new or coming soon.</param>
/// <param name="Hours">English hours.</param>
/// <param name="HoursAr">Arabic hours.</param>
/// <param name="MapX">Pin left, percent.</param>
/// <param name="MapY">Pin top, percent.</param>
/// <param name="Latitude">Latitude.</param>
/// <param name="Longitude">Longitude.</param>
/// <param name="MapUrl">Explicit directions link.</param>
/// <param name="SortOrder">Position.</param>
/// <param name="IsPublished">Whether it is shown.</param>
/// <param name="DirectionsUrl">The link "Get directions" will open.</param>
/// <param name="DeletedAt">When it was archived, for an archived one.</param>
/// <param name="RowVersion">The version an edit starts from.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteLocationDto(
    Guid Id, Guid? GovernorateId, string Name, string NameAr, string Area, string AreaAr, SiteLocationStatus Status, string? Hours, string? HoursAr,
    decimal MapX, decimal MapY, decimal? Latitude, decimal? Longitude, string? MapUrl, int SortOrder, bool IsPublished, string DirectionsUrl, DateTimeOffset? DeletedAt, string RowVersion);

/// <summary>A governorate to create (no id) or update.</summary>
/// <remarks>Layer: Application.</remarks>
public sealed record SaveSiteGovernorateRequest
{
    /// <summary>Gets the governorate to update; null to create one.</summary>
    public Guid? Id { get; init; }

    /// <summary>Gets the identifier, for example <c>zarqa</c>.</summary>
    public string Slug { get; init; } = string.Empty;

    /// <summary>Gets the English name.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Gets the Arabic name.</summary>
    public string NameAr { get; init; } = string.Empty;

    /// <summary>Gets the map label's left position, percent.</summary>
    public decimal MapLabelX { get; init; } = 50;

    /// <summary>Gets the map label's top position, percent.</summary>
    public decimal MapLabelY { get; init; } = 50;

    /// <summary>Gets a value indicating whether it is shown.</summary>
    public bool IsVisible { get; init; } = true;

    /// <summary>Gets the version the edit started from; required for an update.</summary>
    public string? RowVersion { get; init; }
}

/// <summary>A location to create (no id) or update.</summary>
/// <remarks>Layer: Application.</remarks>
public sealed record SaveSiteLocationRequest
{
    /// <summary>Gets the location to update; null to create one.</summary>
    public Guid? Id { get; init; }

    /// <summary>Gets the governorate, or null when not decided.</summary>
    public Guid? GovernorateId { get; init; }

    /// <summary>Gets the English name.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Gets the Arabic name.</summary>
    public string NameAr { get; init; } = string.Empty;

    /// <summary>Gets the English area.</summary>
    public string Area { get; init; } = string.Empty;

    /// <summary>Gets the Arabic area.</summary>
    public string AreaAr { get; init; } = string.Empty;

    /// <summary>Gets whether it is open, new or coming soon.</summary>
    public SiteLocationStatus Status { get; init; } = SiteLocationStatus.Live;

    /// <summary>Gets English hours; empty for the default.</summary>
    public string? Hours { get; init; }

    /// <summary>Gets Arabic hours; empty for the default.</summary>
    public string? HoursAr { get; init; }

    /// <summary>Gets the pin's left position, percent.</summary>
    public decimal MapX { get; init; } = 50;

    /// <summary>Gets the pin's top position, percent.</summary>
    public decimal MapY { get; init; } = 50;

    /// <summary>Gets the latitude, or null.</summary>
    public decimal? Latitude { get; init; }

    /// <summary>Gets the longitude, or null.</summary>
    public decimal? Longitude { get; init; }

    /// <summary>Gets an explicit https directions link, or null.</summary>
    public string? MapUrl { get; init; }

    /// <summary>Gets a value indicating whether it is shown.</summary>
    public bool IsPublished { get; init; } = true;

    /// <summary>Gets the version the edit started from; required for an update.</summary>
    public string? RowVersion { get; init; }
}

/// <summary>Manages the public site's governorates and locations.</summary>
/// <remarks>Layer: Application. Super Admins only. Separate from the gas stations the machines report to.</remarks>
public interface ISiteLocationAdminService
{
    /// <summary>Lists the governorates.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The governorates, in order.</returns>
    Task<IReadOnlyList<SiteGovernorateDto>> ListGovernoratesAsync(CancellationToken cancellationToken = default);

    /// <summary>Creates or updates a governorate.</summary>
    /// <param name="request">The governorate.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Its id.</returns>
    Task<Guid> SaveGovernorateAsync(SaveSiteGovernorateRequest request, CancellationToken cancellationToken = default);

    /// <summary>Deletes a governorate that has no locations.</summary>
    /// <param name="id">The governorate.</param>
    /// <param name="rowVersion">The version the change started from.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that completes when deleted.</returns>
    Task DeleteGovernorateAsync(Guid id, string? rowVersion, CancellationToken cancellationToken = default);

    /// <summary>Moves a governorate one place up or down.</summary>
    /// <param name="id">The governorate.</param>
    /// <param name="up">True to move it earlier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that completes when moved.</returns>
    Task MoveGovernorateAsync(Guid id, bool up, CancellationToken cancellationToken = default);

    /// <summary>Lists the locations, or the archived ones.</summary>
    /// <param name="archived">True for the archive.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The locations, in order.</returns>
    Task<IReadOnlyList<SiteLocationDto>> ListLocationsAsync(bool archived = false, CancellationToken cancellationToken = default);

    /// <summary>Creates or updates a location.</summary>
    /// <param name="request">The location.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Its id.</returns>
    Task<Guid> SaveLocationAsync(SaveSiteLocationRequest request, CancellationToken cancellationToken = default);

    /// <summary>Archives a location.</summary>
    /// <param name="id">The location.</param>
    /// <param name="rowVersion">The version the change started from.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that completes when archived.</returns>
    Task ArchiveLocationAsync(Guid id, string? rowVersion, CancellationToken cancellationToken = default);

    /// <summary>Brings an archived location back.</summary>
    /// <param name="id">The location.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that completes when restored.</returns>
    Task RestoreLocationAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Moves a location one place up or down.</summary>
    /// <param name="id">The location.</param>
    /// <param name="up">True to move it earlier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that completes when moved.</returns>
    Task MoveLocationAsync(Guid id, bool up, CancellationToken cancellationToken = default);
}

/// <summary>The default <see cref="ISiteLocationAdminService"/>.</summary>
/// <remarks>Layer: Application.</remarks>
/// <param name="unitOfWork">Data access.</param>
/// <param name="currentUser">Must be a Super Admin.</param>
/// <param name="localizer">Names things in messages.</param>
/// <param name="governorateValidator">Validates governorates.</param>
/// <param name="locationValidator">Validates locations.</param>
public sealed class SiteLocationAdminService(
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    ILocalizationService localizer,
    IValidator<SaveSiteGovernorateRequest> governorateValidator,
    IValidator<SaveSiteLocationRequest> locationValidator) : ISiteLocationAdminService
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<SiteGovernorateDto>> ListGovernoratesAsync(CancellationToken cancellationToken = default)
    {
        AdminRules.EnsureSuperAdmin(currentUser);

        var governorates = await unitOfWork.Repository<SiteGovernorate, Guid>().ListAsync(new SiteRowsSpecification<SiteGovernorate>(), cancellationToken).ConfigureAwait(false);
        var counts = (await unitOfWork.Repository<SiteLocation, Guid>()
                .GroupAsync(new SiteRowsSpecification<SiteLocation>(l => l.GovernorateId != null), l => l.GovernorateId, (id, rows) => new { Id = id, Count = rows.Count() }, cancellationToken)
                .ConfigureAwait(false))
            .Where(row => row.Id is not null)
            .ToDictionary(row => row.Id!.Value, row => row.Count);

        return
        [
            .. governorates.OrderBy(g => g.SortOrder).ThenBy(g => g.Id).Select(g => new SiteGovernorateDto(
                g.Id, g.Slug, g.Name, g.NameAr, g.MapLabelX, g.MapLabelY, g.SortOrder, g.IsVisible, counts.GetValueOrDefault(g.Id), AdminRules.Token(g.RowVersion))),
        ];
    }

    /// <inheritdoc />
    public async Task<Guid> SaveGovernorateAsync(SaveSiteGovernorateRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        AdminRules.EnsureSuperAdmin(currentUser);
        await governorateValidator.ValidateAndThrowLocalizedAsync(request, cancellationToken).ConfigureAwait(false);

        var repository = unitOfWork.Repository<SiteGovernorate, Guid>();
        SiteGovernorate governorate;
        if (request.Id is { } id)
        {
            governorate = await repository.FirstOrDefaultAsync(new SiteRowsSpecification<SiteGovernorate>(g => g.Id == id, track: true), cancellationToken).ConfigureAwait(false)
                          ?? throw NotFoundException.For(localizer.GetString(ResourceKeys.Site.FieldGovernorate), id);
            AdminRules.EnsureUnchanged(governorate.RowVersion, request.RowVersion);
        }
        else
        {
            var all = await repository.ListAsync(new SiteRowsSpecification<SiteGovernorate>(), cancellationToken).ConfigureAwait(false);
            governorate = new SiteGovernorate { Id = Guid.CreateVersion7(), SortOrder = all.Count == 0 ? 10 : all.Max(g => g.SortOrder) + 10 };
            await repository.AddAsync(governorate, cancellationToken).ConfigureAwait(false);
        }

        governorate.Slug = request.Slug.Trim().ToLowerInvariant();
        governorate.Name = SiteTextRules.Clean(request.Name);
        governorate.NameAr = SiteTextRules.Clean(request.NameAr);
        governorate.MapLabelX = Math.Round(request.MapLabelX, 2);
        governorate.MapLabelY = Math.Round(request.MapLabelY, 2);
        governorate.IsVisible = request.IsVisible;

        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return governorate.Id;
    }

    /// <inheritdoc />
    public async Task DeleteGovernorateAsync(Guid id, string? rowVersion, CancellationToken cancellationToken = default)
    {
        AdminRules.EnsureSuperAdmin(currentUser);

        var repository = unitOfWork.Repository<SiteGovernorate, Guid>();
        var governorate = await repository.FirstOrDefaultAsync(new SiteRowsSpecification<SiteGovernorate>(g => g.Id == id, track: true), cancellationToken).ConfigureAwait(false)
                          ?? throw NotFoundException.For(localizer.GetString(ResourceKeys.Site.FieldGovernorate), id);
        AdminRules.EnsureUnchanged(governorate.RowVersion, rowVersion);

        if (await unitOfWork.Repository<SiteLocation, Guid>().ExistsAsync(l => l.GovernorateId == id, cancellationToken).ConfigureAwait(false))
        {
            throw new BusinessRuleException(ResourceKeys.Site.GovernorateInUse);
        }

        repository.Remove(governorate);
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task MoveGovernorateAsync(Guid id, bool up, CancellationToken cancellationToken = default)
    {
        AdminRules.EnsureSuperAdmin(currentUser);

        var all = (await unitOfWork.Repository<SiteGovernorate, Guid>().ListAsync(new SiteRowsSpecification<SiteGovernorate>(track: true), cancellationToken).ConfigureAwait(false))
            .OrderBy(g => g.SortOrder).ThenBy(g => g.Id).ToList();
        SiteOrdering.Move(all, id, up, g => g.Id, g => g.SortOrder, (g, order) => g.SortOrder = order);
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<SiteLocationDto>> ListLocationsAsync(bool archived = false, CancellationToken cancellationToken = default)
    {
        AdminRules.EnsureSuperAdmin(currentUser);

        var locations = await unitOfWork.Repository<SiteLocation, Guid>()
            .ListAsync(new SiteRowsSpecification<SiteLocation>(archived ? l => l.IsDeleted : null, includeDeleted: archived), cancellationToken)
            .ConfigureAwait(false);
        var governorates = (await unitOfWork.Repository<SiteGovernorate, Guid>().ListAsync(new SiteRowsSpecification<SiteGovernorate>(), cancellationToken).ConfigureAwait(false))
            .ToDictionary(g => g.Id);

        return
        [
            .. locations.OrderBy(l => l.SortOrder).ThenBy(l => l.Id).Select(l =>
            {
                var governorate = l.GovernorateId is { } gid && governorates.TryGetValue(gid, out var g)
                    ? new SiteGovernorateSnapshot(g.Id, g.Slug, g.Name, g.NameAr, g.MapLabelX, g.MapLabelY, g.SortOrder, g.IsVisible)
                    : null;
                var snapshot = new SiteLocationSnapshot(l.Id, l.GovernorateId, l.Name, l.NameAr, l.Area, l.AreaAr, l.Status, l.Hours, l.HoursAr, l.MapX, l.MapY, l.Latitude, l.Longitude, l.MapUrl, l.SortOrder, l.IsPublished);
                return new SiteLocationDto(
                    l.Id, l.GovernorateId, l.Name, l.NameAr, l.Area, l.AreaAr, l.Status, l.Hours, l.HoursAr, l.MapX, l.MapY, l.Latitude, l.Longitude, l.MapUrl,
                    l.SortOrder, l.IsPublished, SitePageView.DirectionsUrl(snapshot, governorate), l.DeletedAt, AdminRules.Token(l.RowVersion));
            }),
        ];
    }

    /// <inheritdoc />
    public async Task<Guid> SaveLocationAsync(SaveSiteLocationRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        AdminRules.EnsureSuperAdmin(currentUser);
        await locationValidator.ValidateAndThrowLocalizedAsync(request, cancellationToken).ConfigureAwait(false);

        if (request.GovernorateId is { } governorateId
            && !await unitOfWork.Repository<SiteGovernorate, Guid>().ExistsAsync(governorateId, cancellationToken).ConfigureAwait(false))
        {
            throw NotFoundException.For(localizer.GetString(ResourceKeys.Site.FieldGovernorate), governorateId);
        }

        var repository = unitOfWork.Repository<SiteLocation, Guid>();
        SiteLocation location;
        if (request.Id is { } id)
        {
            location = await repository.FirstOrDefaultAsync(new SiteRowsSpecification<SiteLocation>(l => l.Id == id, track: true), cancellationToken).ConfigureAwait(false)
                       ?? throw NotFoundException.For(localizer.GetString(ResourceKeys.Site.FieldLocation), id);
            AdminRules.EnsureUnchanged(location.RowVersion, request.RowVersion);
        }
        else
        {
            var orders = await repository.ListAsync(new SiteRowsSpecification<SiteLocation>(), l => l.SortOrder, cancellationToken).ConfigureAwait(false);
            location = new SiteLocation { Id = Guid.CreateVersion7(), SortOrder = orders.Count == 0 ? 10 : orders.Max() + 10 };
            await repository.AddAsync(location, cancellationToken).ConfigureAwait(false);
        }

        location.GovernorateId = request.GovernorateId;
        location.Name = SiteTextRules.Clean(request.Name);
        location.NameAr = SiteTextRules.Clean(request.NameAr);
        location.Area = SiteTextRules.Clean(request.Area);
        location.AreaAr = SiteTextRules.Clean(request.AreaAr);
        location.Status = request.Status;
        location.Hours = SiteTextRules.CleanOptional(request.Hours);
        location.HoursAr = SiteTextRules.CleanOptional(request.HoursAr);
        location.MapX = Math.Round(request.MapX, 2);
        location.MapY = Math.Round(request.MapY, 2);
        location.Latitude = request.Latitude is { } latitude ? Math.Round(latitude, 6) : null;
        location.Longitude = request.Longitude is { } longitude ? Math.Round(longitude, 6) : null;
        location.MapUrl = string.IsNullOrWhiteSpace(request.MapUrl) ? null : request.MapUrl.Trim();
        location.IsPublished = request.IsPublished;

        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return location.Id;
    }

    /// <inheritdoc />
    public async Task ArchiveLocationAsync(Guid id, string? rowVersion, CancellationToken cancellationToken = default)
    {
        AdminRules.EnsureSuperAdmin(currentUser);

        var repository = unitOfWork.Repository<SiteLocation, Guid>();
        var location = await repository.FirstOrDefaultAsync(new SiteRowsSpecification<SiteLocation>(l => l.Id == id, track: true), cancellationToken).ConfigureAwait(false)
                       ?? throw NotFoundException.For(localizer.GetString(ResourceKeys.Site.FieldLocation), id);
        AdminRules.EnsureUnchanged(location.RowVersion, rowVersion);

        repository.Remove(location);
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task RestoreLocationAsync(Guid id, CancellationToken cancellationToken = default)
    {
        AdminRules.EnsureSuperAdmin(currentUser);

        var location = await unitOfWork.Repository<SiteLocation, Guid>()
                           .FirstOrDefaultAsync(new SiteRowsSpecification<SiteLocation>(l => l.Id == id && l.IsDeleted, track: true, includeDeleted: true), cancellationToken)
                           .ConfigureAwait(false)
                       ?? throw NotFoundException.For(localizer.GetString(ResourceKeys.Site.FieldLocation), id);

        // Its governorate may have been deleted while it was archived.
        if (location.GovernorateId is { } governorateId
            && !await unitOfWork.Repository<SiteGovernorate, Guid>().ExistsAsync(governorateId, cancellationToken).ConfigureAwait(false))
        {
            location.GovernorateId = null;
        }

        location.IsDeleted = false;
        location.DeletedAt = null;
        location.DeletedBy = null;
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task MoveLocationAsync(Guid id, bool up, CancellationToken cancellationToken = default)
    {
        AdminRules.EnsureSuperAdmin(currentUser);

        var all = (await unitOfWork.Repository<SiteLocation, Guid>().ListAsync(new SiteRowsSpecification<SiteLocation>(track: true), cancellationToken).ConfigureAwait(false))
            .OrderBy(l => l.SortOrder).ThenBy(l => l.Id).ToList();
        SiteOrdering.Move(all, id, up, l => l.Id, l => l.SortOrder, (l, order) => l.SortOrder = order);
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>Validates a governorate.</summary>
/// <remarks>Layer: Application. "all" and "soon" are filter names on the page, so they cannot be identifiers.</remarks>
public sealed partial class SaveSiteGovernorateRequestValidator : AbstractValidator<SaveSiteGovernorateRequest>
{
    /// <summary>Builds the rules.</summary>
    /// <param name="localizer">Resolves messages in the caller's language.</param>
    public SaveSiteGovernorateRequestValidator(ILocalizationService localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);

        RuleFor(request => request.Slug)
            .Must(slug => SlugPattern().IsMatch(slug?.Trim() ?? string.Empty) && slug!.Trim() is not ("all" or SiteLocationView.SoonFilter))
            .WithMessage(_ => localizer.GetString(ResourceKeys.Site.InvalidSlug, localizer.GetString(ResourceKeys.Site.FieldSlug)));
        RuleFor(request => request.Name).Required(localizer, ResourceKeys.Fields.Name, SiteGovernorate.NameMaxLength);
        RuleFor(request => request.NameAr).Required(localizer, ResourceKeys.Fields.NameAr, SiteGovernorate.NameMaxLength);
        RuleFor(request => request.MapLabelX).InclusiveBetween(0, 100).WithMessage(_ => localizer.GetString(ResourceKeys.Validation.Range, localizer.GetString(ResourceKeys.Site.FieldMapPosition), 0, 100));
        RuleFor(request => request.MapLabelY).InclusiveBetween(0, 100).WithMessage(_ => localizer.GetString(ResourceKeys.Validation.Range, localizer.GetString(ResourceKeys.Site.FieldMapPosition), 0, 100));
    }

    [GeneratedRegex("^[a-z0-9-]{1,32}$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 100)]
    private static partial Regex SlugPattern();
}

/// <summary>Validates a location.</summary>
/// <remarks>Layer: Application.</remarks>
public sealed class SaveSiteLocationRequestValidator : AbstractValidator<SaveSiteLocationRequest>
{
    /// <summary>Builds the rules.</summary>
    /// <param name="localizer">Resolves messages in the caller's language.</param>
    public SaveSiteLocationRequestValidator(ILocalizationService localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);

        RuleFor(request => request.Name).Required(localizer, ResourceKeys.Fields.Name, SiteLocation.NameMaxLength);
        RuleFor(request => request.NameAr).Required(localizer, ResourceKeys.Fields.NameAr, SiteLocation.NameMaxLength);
        RuleFor(request => request.Area).Required(localizer, ResourceKeys.Site.FieldArea, SiteLocation.NameMaxLength);
        RuleFor(request => request.AreaAr).Required(localizer, ResourceKeys.Site.FieldAreaAr, SiteLocation.NameMaxLength);
        RuleFor(request => request.Hours).Optional(localizer, ResourceKeys.Site.FieldHours, SiteLocation.HoursMaxLength);
        RuleFor(request => request.HoursAr).Optional(localizer, ResourceKeys.Site.FieldHours, SiteLocation.HoursMaxLength);
        RuleFor(request => request.Status).IsInEnum().WithMessage(_ => localizer.GetString(ResourceKeys.Validation.Required, localizer.GetString(ResourceKeys.Site.FieldValue)));
        RuleFor(request => request.MapX).InclusiveBetween(0, 100).WithMessage(_ => localizer.GetString(ResourceKeys.Validation.Range, localizer.GetString(ResourceKeys.Site.FieldMapPosition), 0, 100));
        RuleFor(request => request.MapY).InclusiveBetween(0, 100).WithMessage(_ => localizer.GetString(ResourceKeys.Validation.Range, localizer.GetString(ResourceKeys.Site.FieldMapPosition), 0, 100));
        RuleFor(request => request.Latitude).InclusiveBetween(-90, 90).When(request => request.Latitude is not null)
            .WithMessage(_ => localizer.GetString(ResourceKeys.Validation.Range, localizer.GetString(ResourceKeys.Site.FieldLatitude), -90, 90));
        RuleFor(request => request.Longitude).InclusiveBetween(-180, 180).When(request => request.Longitude is not null)
            .WithMessage(_ => localizer.GetString(ResourceKeys.Validation.Range, localizer.GetString(ResourceKeys.Site.FieldLongitude), -180, 180));
        RuleFor(request => request.Longitude)
            .Must((request, longitude) => (request.Latitude is null) == (longitude is null))
            .WithMessage(_ => localizer.GetString(ResourceKeys.Site.CoordinatesPair));
        RuleFor(request => request.MapUrl)
            .Must(url => string.IsNullOrWhiteSpace(url) || (url.Trim().Length <= SiteLocation.MapUrlMaxLength && SiteTextRules.IsHttpsUrl(url)))
            .WithMessage(_ => localizer.GetString(ResourceKeys.Site.InvalidUrl, localizer.GetString(ResourceKeys.Site.FieldMapUrl)));
    }
}
