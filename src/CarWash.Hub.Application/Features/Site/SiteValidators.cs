using System.Text;
using System.Text.RegularExpressions;
using CarWash.Hub.Application.Abstractions.Services;
using CarWash.Hub.Application.Common.Constants;
using CarWash.Hub.Application.Common.Validation;
using CarWash.Hub.Application.Features.Site.Catalog;
using CarWash.Hub.Domain.Entities.Site;
using FluentValidation;

namespace CarWash.Hub.Application.Features.Site;

/// <summary>How the site's plain-text fields are cleaned before they are stored.</summary>
/// <remarks>
/// Layer: Application. Everything stays plain text - the site never renders it as HTML - but control
/// characters are removed, line breaks normalised, and the bidi embedding and override characters
/// dropped: those can make text display in a different order from how it reads, a known spoofing
/// trick. Isolates and direction marks stay; mixed Arabic and Latin wording legitimately uses them.
/// </remarks>
public static partial class SiteTextRules
{
    /// <summary>Cleans a required value: trimmed, controls removed, line breaks as \n.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The cleaned value.</returns>
    public static string Clean(string? value) => Clean(value, keepLineBreaks: true, stripAllBidi: false);

    /// <summary>Cleans an optional value; empty becomes null.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The cleaned value, or null.</returns>
    public static string? CleanOptional(string? value)
    {
        var cleaned = Clean(value);
        return cleaned.Length == 0 ? null : cleaned;
    }

    /// <summary>Cleans text typed by a public visitor: every bidi control removed too.</summary>
    /// <param name="value">The value.</param>
    /// <param name="keepLineBreaks">Whether line breaks are kept (a message) or turned into spaces (a name).</param>
    /// <returns>The cleaned value.</returns>
    public static string CleanVisitorText(string? value, bool keepLineBreaks) => Clean(value, keepLineBreaks, stripAllBidi: true);

    /// <summary>Keeps an uploaded file's name for reference: no path, no controls, bounded.</summary>
    /// <param name="fileName">The name as uploaded.</param>
    /// <returns>A safe name, or null.</returns>
    public static string? FileName(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return null;
        }

        var name = Clean(Path.GetFileName(fileName.Replace('\\', '/')), keepLineBreaks: false, stripAllBidi: true);
        return name.Length == 0 ? null : name[..Math.Min(name.Length, SiteMedia.FileNameMaxLength)];
    }

    /// <summary>Whether a value is an absolute https link.</summary>
    /// <param name="value">The value.</param>
    /// <returns>True for <c>https://host/...</c>.</returns>
    public static bool IsHttpsUrl(string? value) =>
        Uri.TryCreate(value?.Trim(), UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps && !string.IsNullOrEmpty(uri.Host);

    /// <summary>A phone number's digits, with Arabic-Indic digits read as their values and Jordanian forms unified.</summary>
    /// <param name="phone">The number as typed.</param>
    /// <returns>For example <c>962790383666</c> for "079 038 3666" or "+962 79 038 3666".</returns>
    public static string PhoneDigits(string? phone)
    {
        var digits = new StringBuilder();
        foreach (var c in phone ?? string.Empty)
        {
            if (char.IsDigit(c))
            {
                digits.Append((char)('0' + (int)char.GetNumericValue(c)));
            }
        }

        var text = digits.ToString();
        if (text.StartsWith("00", StringComparison.Ordinal))
        {
            text = text[2..];
        }
        else if (text.Length == 10 && text[0] == '0')
        {
            text = "962" + text[1..];
        }

        return text;
    }

    /// <summary>Whether a phone number looks real: allowed characters only, 8 to 15 digits.</summary>
    /// <param name="phone">The number as typed.</param>
    /// <returns>True when it does.</returns>
    public static bool IsPhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone) || !PhoneCharacters().IsMatch(phone.Trim()))
        {
            return false;
        }

        var count = phone.Count(char.IsDigit);
        return count is >= 8 and <= 15;
    }

    /// <summary>How many links a message holds.</summary>
    /// <param name="text">The message.</param>
    /// <returns>The count.</returns>
    public static int LinkCount(string? text) => string.IsNullOrEmpty(text) ? 0 : LinkPattern().Count(text);

    private static string Clean(string? value, bool keepLineBreaks, bool stripAllBidi)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(value.Length);
        foreach (var c in value.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n'))
        {
            if (c == '\n')
            {
                builder.Append(keepLineBreaks ? '\n' : ' ');
            }
            else if (c == '\t')
            {
                builder.Append(' ');
            }
            else if (char.IsControl(c) || c is >= '\u202A' and <= '\u202E')
            {
                // dropped
            }
            else if (stripAllBidi && (c is '\u200E' or '\u200F' or '\u061C' || c is >= '\u2066' and <= '\u2069'))
            {
                // dropped
            }
            else
            {
                builder.Append(c);
            }
        }

        return builder.ToString().Trim();
    }

    [GeneratedRegex(@"^[+0-9\u0660-\u0669\u06F0-\u06F9 ()\-]{7,32}$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 100)]
    private static partial Regex PhoneCharacters();

    [GeneratedRegex(@"(https?://|www\.)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex LinkPattern();
}

/// <summary>Validates a batch of text changes against the catalog.</summary>
/// <remarks>Layer: Application. Errors are keyed by the text's key, so the editor marks the right field.</remarks>
public sealed class SaveSiteTextsRequestValidator : AbstractValidator<SaveSiteTextsRequest>
{
    /// <summary>Builds the rules.</summary>
    /// <param name="localizer">Resolves messages in the caller's language.</param>
    public SaveSiteTextsRequestValidator(ILocalizationService localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);

        RuleForEach(request => request.Texts).Custom((change, context) =>
        {
            var entry = SiteCatalog.FindText(change.Key);
            if (entry is null)
            {
                context.AddFailure(change.Key ?? string.Empty, localizer.GetString(ResourceKeys.Site.UnknownKey, change.Key ?? string.Empty));
                return;
            }

            var label = localizer.IsArabic ? entry.LabelAr : entry.Label;
            foreach (var (value, suffix) in new[] { (change.Value, string.Empty), (change.ValueAr, " (AR)") })
            {
                var cleaned = SiteTextRules.Clean(value);
                if (cleaned.Length == 0)
                {
                    context.AddFailure(change.Key, localizer.GetString(ResourceKeys.Validation.Required, label + suffix));
                }
                else if (cleaned.Length > entry.MaxLength)
                {
                    context.AddFailure(change.Key, localizer.GetString(ResourceKeys.Validation.MaxLength, label + suffix, entry.MaxLength));
                }
            }
        });
    }
}

/// <summary>Validates a list entry against its list's definition.</summary>
/// <remarks>Layer: Application.</remarks>
public sealed class SaveSiteListItemRequestValidator : AbstractValidator<SaveSiteListItemRequest>
{
    /// <summary>Builds the rules.</summary>
    /// <param name="localizer">Resolves messages in the caller's language.</param>
    public SaveSiteListItemRequestValidator(ILocalizationService localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);

        RuleFor(request => request.ListKey)
            .Must(key => SiteCatalog.FindList(key) is not null)
            .WithMessage(request => localizer.GetString(ResourceKeys.Site.UnknownKey, request.ListKey));

        RuleFor(request => request).Custom((request, context) =>
        {
            var definition = SiteCatalog.FindList(request.ListKey);
            if (definition is null)
            {
                return;
            }

            string Label(SiteListField field, string fallbackKey)
            {
                var spec = definition.Fields.FirstOrDefault(f => f.Field == field);
                return spec is null ? localizer.GetString(fallbackKey) : localizer.IsArabic ? spec.LabelAr : spec.Label;
            }

            int Max(SiteListField field, int fallback) => definition.Fields.FirstOrDefault(f => f.Field == field)?.MaxLength ?? fallback;

            void Text(string property, string? value, string label, int max, bool required)
            {
                var cleaned = SiteTextRules.Clean(value);
                if (required && cleaned.Length == 0)
                {
                    context.AddFailure(property, localizer.GetString(ResourceKeys.Validation.Required, label));
                }
                else if (cleaned.Length > max)
                {
                    context.AddFailure(property, localizer.GetString(ResourceKeys.Validation.MaxLength, label, max));
                }
            }

            var isChild = request.ParentId is not null;
            var titleLabel = isChild ? (localizer.IsArabic ? definition.ChildLabelAr : definition.ChildLabel) ?? localizer.GetString(ResourceKeys.Site.FieldTitle) : Label(SiteListField.Title, ResourceKeys.Site.FieldTitle);
            var titleMax = Math.Min(Max(SiteListField.Title, SiteListItem.TitleMaxLength), SiteListItem.TitleMaxLength);
            Text(nameof(request.Title), request.Title, titleLabel, titleMax, required: true);
            Text(nameof(request.TitleAr), request.TitleAr, titleLabel + " (AR)", titleMax, required: true);

            if (isChild)
            {
                return;
            }

            if (definition.Uses(SiteListField.Subtitle))
            {
                var label = Label(SiteListField.Subtitle, ResourceKeys.Site.FieldTitle);
                var max = Math.Min(Max(SiteListField.Subtitle, SiteListItem.SubtitleMaxLength), SiteListItem.SubtitleMaxLength);
                Text(nameof(request.Subtitle), request.Subtitle, label, max, required: true);
                Text(nameof(request.SubtitleAr), request.SubtitleAr, label + " (AR)", max, required: true);
            }

            if (definition.Uses(SiteListField.Detail))
            {
                var label = Label(SiteListField.Detail, ResourceKeys.Site.FieldTitle);
                var max = Math.Min(Max(SiteListField.Detail, SiteListItem.DetailMaxLength), SiteListItem.DetailMaxLength);
                Text(nameof(request.Detail), request.Detail, label, max, required: true);
                Text(nameof(request.DetailAr), request.DetailAr, label + " (AR)", max, required: true);
            }

            if (definition.Uses(SiteListField.Value))
            {
                Text(nameof(request.Value), request.Value, Label(SiteListField.Value, ResourceKeys.Site.FieldValue), Math.Min(Max(SiteListField.Value, SiteListItem.ValueMaxLength), SiteListItem.ValueMaxLength), required: true);
            }

            if (definition.Uses(SiteListField.Number) && request.Number is not (>= 0 and <= 100))
            {
                context.AddFailure(nameof(request.Number), localizer.GetString(ResourceKeys.Validation.Range, Label(SiteListField.Number, ResourceKeys.Site.FieldNumber), 0, 100));
            }

            if (definition.Uses(SiteListField.Status) && (request.Status is null || !Enum.IsDefined(request.Status.Value)))
            {
                context.AddFailure(nameof(request.Status), localizer.GetString(ResourceKeys.Validation.Required, Label(SiteListField.Status, ResourceKeys.Site.FieldValue)));
            }
        });
    }
}

/// <summary>Validates the contact details and page wording.</summary>
/// <remarks>Layer: Application.</remarks>
public sealed partial class SaveSiteSettingsRequestValidator : AbstractValidator<SaveSiteSettingsRequest>
{
    /// <summary>Builds the rules.</summary>
    /// <param name="localizer">Resolves messages in the caller's language.</param>
    public SaveSiteSettingsRequestValidator(ILocalizationService localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);

        RuleFor(request => request.PhoneE164)
            .Must(phone => E164().IsMatch(phone?.Trim() ?? string.Empty))
            .WithMessage(_ => localizer.GetString(ResourceKeys.Site.InvalidPhone, localizer.GetString(ResourceKeys.Site.FieldPhone)));
        RuleFor(request => request.PhoneDisplay).Required(localizer, ResourceKeys.Site.FieldPhoneDisplay, SiteSettings.PhoneDisplayMaxLength);
        RuleFor(request => request.PhoneDisplayIntl).Required(localizer, ResourceKeys.Site.FieldPhoneDisplay, SiteSettings.PhoneDisplayMaxLength);
        RuleFor(request => request.Email)
            .Required(localizer, ResourceKeys.Fields.Email, SiteSettings.EmailMaxLength)
            .EmailAddress().WithMessage(_ => localizer.GetString(ResourceKeys.Validation.InvalidEmail, localizer.GetString(ResourceKeys.Fields.Email)));
        RuleFor(request => request.FacebookUrl)
            .Required(localizer, ResourceKeys.Site.FieldFacebook, SiteSettings.UrlMaxLength)
            .Must(SiteTextRules.IsHttpsUrl).WithMessage(_ => localizer.GetString(ResourceKeys.Site.InvalidUrl, localizer.GetString(ResourceKeys.Site.FieldFacebook)));
        RuleFor(request => request.MetaTitle).Required(localizer, ResourceKeys.Site.FieldMetaTitle, SiteSettings.MetaTitleMaxLength);
        RuleFor(request => request.MetaTitleAr).Required(localizer, ResourceKeys.Site.FieldMetaTitle, SiteSettings.MetaTitleMaxLength);
        RuleFor(request => request.MetaDescription).Required(localizer, ResourceKeys.Site.FieldMetaDescription, SiteSettings.MetaDescriptionMaxLength);
        RuleFor(request => request.MetaDescriptionAr).Required(localizer, ResourceKeys.Site.FieldMetaDescription, SiteSettings.MetaDescriptionMaxLength);
    }

    [GeneratedRegex(@"^\+[1-9][0-9]{7,14}$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 100)]
    private static partial Regex E164();
}
