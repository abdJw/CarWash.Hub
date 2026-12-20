using System.Net;
using System.Net.Sockets;

namespace CarWash.Hub.Site.Hosting;

/// <summary>The visitor's address as the rate limits and the stored request see it.</summary>
/// <remarks>
/// Layer: Site. An IPv4 address carried in IPv6 form is unwrapped, so one visitor is not two. An IPv6
/// address is reduced to its /64 - one household or phone usually owns the whole block and can pick
/// any address in it - so cycling addresses within it does not escape a limit.
/// </remarks>
public static class ClientAddress
{
    /// <summary>Normalises an address.</summary>
    /// <param name="address">The connection's remote address.</param>
    /// <returns>For example <c>203.0.113.7</c> or <c>2001:db8:1:2::/64</c>; <c>unknown</c> without one.</returns>
    public static string Normalize(IPAddress? address)
    {
        if (address is null)
        {
            return "unknown";
        }

        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (address.AddressFamily != AddressFamily.InterNetworkV6)
        {
            return address.ToString();
        }

        var bytes = address.GetAddressBytes();
        Array.Clear(bytes, 8, 8);
        return new IPAddress(bytes) + "/64";
    }

    /// <summary>The request's normalised address.</summary>
    /// <param name="context">The request.</param>
    /// <returns>The address.</returns>
    public static string Of(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return Normalize(context.Connection.RemoteIpAddress);
    }
}
