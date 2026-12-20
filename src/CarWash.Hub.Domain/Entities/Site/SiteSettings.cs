using CarWash.Hub.Domain.Common;

namespace CarWash.Hub.Domain.Entities.Site;

/// <summary>The public site's contact details and search-engine wording. One row.</summary>
/// <remarks>Layer: Domain. Part of the editable draft.</remarks>
public class SiteSettings : AuditableEntity<Guid>, IHasRowVersion
{
    /// <summary>The longest phone number in international form.</summary>
    public const int PhoneMaxLength = 20;

    /// <summary>The longest phone number as displayed.</summary>
    public const int PhoneDisplayMaxLength = 32;

    /// <summary>The longest e-mail address.</summary>
    public const int EmailMaxLength = 254;

    /// <summary>The longest link.</summary>
    public const int UrlMaxLength = 500;

    /// <summary>The longest page title, in either language.</summary>
    public const int MetaTitleMaxLength = 120;

    /// <summary>The longest page description, in either language.</summary>
    public const int MetaDescriptionMaxLength = 300;

    /// <summary>Gets or sets the phone number in international form, for <c>tel:</c> links, for example <c>+962790383666</c>.</summary>
    public string PhoneE164 { get; set; } = string.Empty;

    /// <summary>Gets or sets the phone number as written locally, for example <c>079 038 3666</c>.</summary>
    public string PhoneDisplay { get; set; } = string.Empty;

    /// <summary>Gets or sets the phone number as written internationally, for example <c>+962 79 038 3666</c>.</summary>
    public string PhoneDisplayIntl { get; set; } = string.Empty;

    /// <summary>Gets or sets the public e-mail address.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>Gets or sets the Facebook page link.</summary>
    public string FacebookUrl { get; set; } = string.Empty;

    /// <summary>Gets or sets the English page title.</summary>
    public string MetaTitle { get; set; } = string.Empty;

    /// <summary>Gets or sets the Arabic page title.</summary>
    public string MetaTitleAr { get; set; } = string.Empty;

    /// <summary>Gets or sets the English page description for search engines.</summary>
    public string MetaDescription { get; set; } = string.Empty;

    /// <summary>Gets or sets the Arabic page description for search engines.</summary>
    public string MetaDescriptionAr { get; set; } = string.Empty;

    /// <inheritdoc />
    public byte[] RowVersion { get; set; } = [];
}
