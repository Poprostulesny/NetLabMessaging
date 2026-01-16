using System.Net;
using System.Net.Sockets;

namespace NetLab.Core.Utils;

public static class DnsEndpointResolver
{
    /// <summary>
    /// Converts a hostname or textual IP address into an IPEndPoint.
    ///
    /// Must:
    /// - If hostOrIp parses as an IP address, use it.
    /// - Otherwise resolve with DNS (Dns.GetHostAddressesAsync).
    /// - If multiple addresses are returned, try to prefer InterNetwork (IPv4), otherwise take the first.
    /// - Throw SocketException / InvalidOperationException on resolution failure.
    ///
    /// Returns:
    /// - A resolved IPEndPoint using the supplied port.
    /// </summary>
    public static async Task<IPEndPoint> ParseOrResolveAsync(string hostOrIp, int port, CancellationToken ct)
    {   
        
        if (IPAddress.TryParse(hostOrIp,  out IPAddress? address)  == true)
        {
            return new IPEndPoint(address, port);
        }
        var t = await Dns.GetHostAddressesAsync(hostOrIp,ct);
        var resolvedAddress = t.FirstOrDefault(addr => addr.AddressFamily == AddressFamily.InterNetwork) ?? t.FirstOrDefault();
        if (resolvedAddress == null)
        {
            throw new InvalidOperationException($"Could not resolve host '{hostOrIp}' to an IP address.");
        }
        return new IPEndPoint(resolvedAddress, port);
    }
}
