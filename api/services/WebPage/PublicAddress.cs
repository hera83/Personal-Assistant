using System.Net;
using System.Net.Sockets;

namespace api.Services.WebPage;

/// <summary>
/// Afgør, om en IP-adresse er offentlig, så Læs webside aldrig kan bruges til at læse tjenester på denne maskine eller i det lokale
/// net (SSRF). Spærrer loopback, private net, link-local, CGNAT, multicast, dokumentations- og reserverede net for IPv4 og IPv6,
/// og IPv6-adresser, der gemmer en IPv4-adresse (mapped, NAT64, 6to4 og Teredo). Ren hjælper.
/// </summary>
public static class PublicAddress
{
    private static readonly (uint Network, int Prefix)[] BlockedIpv4 =
    [
        (Ipv4(0, 0, 0, 0), 8),        // "dette net"
        (Ipv4(10, 0, 0, 0), 8),       // privat
        (Ipv4(100, 64, 0, 0), 10),    // CGNAT
        (Ipv4(127, 0, 0, 0), 8),      // loopback
        (Ipv4(169, 254, 0, 0), 16),   // link-local (fx cloud-metadata på 169.254.169.254)
        (Ipv4(172, 16, 0, 0), 12),    // privat
        (Ipv4(192, 0, 0, 0), 24),     // IETF-protokoller
        (Ipv4(192, 0, 2, 0), 24),     // dokumentation
        (Ipv4(192, 88, 99, 0), 24),   // 6to4-relæ
        (Ipv4(192, 168, 0, 0), 16),   // privat
        (Ipv4(198, 18, 0, 0), 15),    // benchmark
        (Ipv4(198, 51, 100, 0), 24),  // dokumentation
        (Ipv4(203, 0, 113, 0), 24),   // dokumentation
        (Ipv4(224, 0, 0, 0), 4),      // multicast
        (Ipv4(240, 0, 0, 0), 4)       // reserveret og broadcast
    ];

    public static bool IsPublic(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        return address.AddressFamily switch
        {
            AddressFamily.InterNetwork => IsPublicIpv4(address),
            AddressFamily.InterNetworkV6 => IsPublicIpv6(address),
            _ => false
        };
    }

    private static bool IsPublicIpv4(IPAddress address)
    {
        var bytes = address.GetAddressBytes();
        var value = Ipv4(bytes[0], bytes[1], bytes[2], bytes[3]);
        foreach (var (network, prefix) in BlockedIpv4)
        {
            var mask = prefix == 0 ? 0u : uint.MaxValue << (32 - prefix);
            if ((value & mask) == (network & mask))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsPublicIpv6(IPAddress address)
    {
        if (address.Equals(IPAddress.IPv6Any) || address.Equals(IPAddress.IPv6Loopback) || address.IsIPv6LinkLocal || address.IsIPv6SiteLocal ||
            address.IsIPv6Multicast || address.IsIPv6UniqueLocal || address.IsIPv6Teredo)
        {
            return false;
        }

        var bytes = address.GetAddressBytes();

        // IPv4-kompatibel (::a.b.c.d, forældet): de første 96 bit er 0.
        if (bytes.Take(12).All(x => x == 0))
        {
            return false;
        }

        // NAT64 (64:ff9b::/96): IPv4-adressen ligger i de sidste 32 bit og skal selv være offentlig.
        if (bytes[0] == 0x00 && bytes[1] == 0x64 && bytes[2] == 0xff && bytes[3] == 0x9b && bytes.Skip(4).Take(8).All(x => x == 0))
        {
            return IsPublicIpv4(new IPAddress(bytes[12..16]));
        }

        // NAT64 til lokal brug (64:ff9b:1::/48), 6to4 (2002::/16), dokumentation (2001:db8::/32) og discard (100::/64) spærres helt.
        if ((bytes[0] == 0x00 && bytes[1] == 0x64 && bytes[2] == 0xff && bytes[3] == 0x9b && bytes[4] == 0x00 && bytes[5] == 0x01) ||
            (bytes[0] == 0x20 && bytes[1] == 0x02) ||
            (bytes[0] == 0x20 && bytes[1] == 0x01 && bytes[2] == 0x0d && bytes[3] == 0xb8) ||
            (bytes[0] == 0x01 && bytes[1] == 0x00 && bytes.Skip(2).Take(6).All(x => x == 0)))
        {
            return false;
        }

        return true;
    }

    private static uint Ipv4(byte a, byte b, byte c, byte d) => ((uint)a << 24) | ((uint)b << 16) | ((uint)c << 8) | d;

    private static uint Ipv4(int a, int b, int c, int d) => Ipv4((byte)a, (byte)b, (byte)c, (byte)d);
}
