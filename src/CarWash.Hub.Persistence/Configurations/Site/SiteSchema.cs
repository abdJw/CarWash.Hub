namespace CarWash.Hub.Persistence.Configurations.Site;

/// <summary>The SQL schema that holds the public site's tables.</summary>
/// <remarks>
/// Layer: Persistence. Everything the public site and its CMS store lives in <c>site.*</c>, apart from
/// the operational tables in <c>dbo</c>, so the two can be told apart, backed up or granted separately.
/// </remarks>
public static class SiteSchema
{
    /// <summary>The schema name.</summary>
    public const string Name = "site";
}
