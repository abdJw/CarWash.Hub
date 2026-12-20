namespace CarWash.Hub.Domain.Enums;

/// <summary>The state of a stop on the public site's "solutions route".</summary>
/// <remarks>Layer: Domain. Stored as <c>tinyint</c>; zero is deliberately unused.</remarks>
public enum SiteItemStatus : byte
{
    /// <summary>Available now: a sky-blue stop with a ripple.</summary>
    Live = 1,

    /// <summary>Coming soon: a gold spinning stop.</summary>
    Soon = 2,

    /// <summary>On the way: a gold spinning stop with the "on the way" label.</summary>
    OnTheWay = 3,
}
