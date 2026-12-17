using System.Net;
using System.Net.Sockets;

namespace Embarance.Security;

/// <summary>
/// Loopback and private (RFC 1918, unique local IPv6) addresses: the server itself and its container network. Behind the
/// reverse proxy the address is the original client's, so a request from the internet is never internal.
/// </summary>
public static class InternalNetwork
{
    public static bool Contains(IPAddress? address)
    {
        if (address is null)
        {
            return false;
        }

        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (IPAddress.IsLoopback(address))
        {
            return true;
        }

        if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            return address.IsIPv6UniqueLocal || address.IsIPv6LinkLocal;
        }

        var bytes = address.GetAddressBytes();
        return bytes[0] == 10
               || (bytes[0] == 172 && bytes[1] is >= 16 and <= 31)
               || (bytes[0] == 192 && bytes[1] == 168);
    }
}
