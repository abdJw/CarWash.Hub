using CarWash.Hub.Application.Features.Dashboard;

namespace CarWash.Hub.Web.Components.Admin;

/// <summary>Where the administration pages are, for links from elsewhere in the dashboard.</summary>
/// <remarks>Layer: Web.</remarks>
public static class AdminLinks
{
    /// <summary>Returns a station's page.</summary>
    /// <param name="stationId">The station.</param>
    /// <returns>A path relative to the base address.</returns>
    public static string Station(Guid stationId) => $"admin/stations/{stationId}";

    /// <summary>Returns the page of the station a machine stands at, or null when it has none.</summary>
    /// <param name="machine">The machine.</param>
    /// <returns>A path relative to the base address, or null.</returns>
    public static string? StationOf(MachineCardDto machine) => machine?.GasStationId is { } id ? Station(id) : null;
}
