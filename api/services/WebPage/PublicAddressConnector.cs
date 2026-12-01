using System.Net;
using System.Net.Sockets;

namespace api.Services.WebPage;

/// <summary>
/// ConnectCallback til den navngivne klient WebPageService.HttpClientName. Slår værten op og forbinder kun, når alle adresserne er
/// offentlige (PublicAddress). Tjekket og forbindelsen bruger det samme opslag, så et DNS-svar, der skifter imellem (DNS rebinding),
/// ikke kan føre til et privat net. Gælder også hver omdirigering, fordi den åbner en ny forbindelse.
/// </summary>
public static class PublicAddressConnector
{
    public static ValueTask<Stream> ConnectAsync(SocketsHttpConnectionContext context, CancellationToken cancellationToken) =>
        ConnectAsync(context.DnsEndPoint, (host, token) => Dns.GetHostAddressesAsync(host, token), cancellationToken);

    /// <summary>Med et andet DNS-opslag til tests.</summary>
    public static async ValueTask<Stream> ConnectAsync(DnsEndPoint endPoint, Func<string, CancellationToken, Task<IPAddress[]>> resolve,
        CancellationToken cancellationToken)
    {
        var addresses = IPAddress.TryParse(endPoint.Host, out var literal) ? [literal] : await resolve(endPoint.Host, cancellationToken);
        if (addresses.Length == 0 || addresses.Any(x => !PublicAddress.IsPublic(x)))
        {
            throw BlockedException(endPoint.Host);
        }

        Exception? last = null;
        foreach (var address in addresses)
        {
            var socket = new Socket(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
            try
            {
                await socket.ConnectAsync(new IPEndPoint(address, endPoint.Port), cancellationToken);
                return new NetworkStream(socket, ownsSocket: true);
            }
            catch (Exception ex)
            {
                // Lukkes også ved annullering. Kun netværksfejl giver et forsøg med næste adresse.
                socket.Dispose();
                if (ex is not (SocketException or IOException))
                {
                    throw;
                }

                last = ex;
            }
        }

        throw last ?? new SocketException((int)SocketError.HostNotFound);
    }

    public static WebPageException BlockedException(string host) =>
        new(HttpStatusCode.Forbidden, $"Adressen {host} peger på denne maskine eller et privat net og må ikke læses. Kun offentlige websider kan læses.");
}
