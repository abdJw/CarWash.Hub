namespace CarWash.Hub.Domain.Enums;

/// <summary>Where a public-site location stands, which sets its colour, shape and label on the map.</summary>
/// <remarks>Layer: Domain. Stored as <c>tinyint</c>; zero is deliberately unused.</remarks>
public enum SiteLocationStatus : byte
{
    /// <summary>Open now: a sky-blue circle.</summary>
    Live = 1,

    /// <summary>Recently opened and open now: a mint square, labelled "New · Open now".</summary>
    New = 2,

    /// <summary>Not open yet: a gold diamond that links to the partnership section.</summary>
    ComingSoon = 3,
}
