using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using api.Services.WebPush.Dtos.Push;
using api.Services.WebPush.Interfaces;

namespace api.Services.WebPush;

/// <summary>
/// Web Push (light pattern med HTTP, step 19): krypterer beskeden til browserens nøgler (RFC 8291) og sender den til abonnementets adresse
/// hos browserens push-tjeneste med VAPID (RFC 8292). Hvert abonnement har sin egen adresse, så klienten har ingen fast BaseAddress, og kun
/// kendte push-tjenester over https er tilladt (WebPushHosts). Den navngivne klient HttpClientName har kort connect-timeout og følger ikke
/// redirects. Fejl oversættes efter services.md regel 15, og 404 og 410 (udløbet abonnement) er et udfald og ikke en fejl.
/// </summary>
public class WebPushService(IHttpClientFactory httpClientFactory, WebPushKeyStore keyStore, IConfiguration configuration, TimeProvider time)
    : IWebPushService
{
    public const string HttpClientName = "WebPush";
    public const string SubjectName = "WebPush:Subject";
    public const string TimeoutName = "WebPush:TimeoutSeconds";

    /// <summary>Kontakten i VAPID, når WebPush:Subject ikke er sat. Apple kræver en rigtig adresse (manualen).</summary>
    public const string DefaultSubject = "mailto:admin@localhost";

    /// <summary>Hvor længe push-tjenesten må gemme beskeden, når enheden er slukket (sekunder).</summary>
    private const int TimeToLiveSeconds = 24 * 60 * 60;

    public string PublicKey => keyStore.Get().PublicKey;

    public async Task<SendPushResult> SendAsync(PushSubscriptionDto subscription, PushMessageDto message, CancellationToken cancellationToken = default)
    {
        var endpoint = WebPushHosts.Validate(subscription.Endpoint)
                       ?? throw new WebPushException(HttpStatusCode.BadRequest, "Adressen er ikke en kendt push-tjeneste over https.");
        if (!Base64Url.TryDecode(subscription.P256dh, out var userAgentKey) || userAgentKey.Length != 65 || userAgentKey[0] != 0x04 ||
            !Base64Url.TryDecode(subscription.Auth, out var authSecret) || authSecret.Length != 16)
        {
            throw new WebPushException(HttpStatusCode.BadRequest, "Abonnementets nøgler er ugyldige.");
        }

        var keys = keyStore.Get();
        var payload = JsonSerializer.SerializeToUtf8Bytes(message);
        if (payload.Length > WebPushEncryption.MaxPayloadBytes)
        {
            throw new WebPushException(HttpStatusCode.BadRequest, $"Beskeden er for stor til push ({payload.Length} bytes).");
        }

        var subject = configuration[SubjectName] is { Length: > 0 } configured ? configured.Trim() : DefaultSubject;
        var token = VapidToken.Create(VapidToken.Audience(endpoint), subject, time.GetUtcNow().AddHours(12), keys);
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = new ByteArrayContent(WebPushEncryption.Encrypt(payload, userAgentKey, authSecret))
        };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        request.Content.Headers.ContentEncoding.Add("aes128gcm");
        request.Headers.TryAddWithoutValidation("TTL", TimeToLiveSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture));
        request.Headers.TryAddWithoutValidation("Urgency", message.Urgent ? "high" : "normal");
        request.Headers.TryAddWithoutValidation("Authorization", VapidToken.Authorization(token, keys));

        using var client = httpClientFactory.CreateClient(HttpClientName);
        client.Timeout = TimeSpan.FromSeconds(Math.Clamp(configuration.GetValue(TimeoutName, 30), 1, 120));
        using var response = await SendAsync(client, request, endpoint, cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            return SendPushResult.Sent;
        }

        if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone)
        {
            return SendPushResult.Expired;
        }

        var raw = (await response.Content.ReadAsStringAsync(cancellationToken)).Trim();
        var detail = raw.Length == 0 ? $"{(int)response.StatusCode}." : raw[..Math.Min(300, raw.Length)];
        var host = endpoint.Host;
        throw response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => new WebPushException(HttpStatusCode.BadGateway,
                $"Push-tjenesten {host} afviste appens VAPID-nøgle ({WebPushKeyStore.PublicKeyName}, {WebPushKeyStore.PrivateKeyName} og {SubjectName}). Svar: {detail}",
                response.StatusCode),
            HttpStatusCode.Forbidden => new WebPushException(HttpStatusCode.Forbidden,
                $"Push-tjenesten {host} giver ikke appens VAPID-nøgle adgang til abonnementet. Det er lavet med en anden nøgle, eller {SubjectName} er ikke en rigtig adresse. Svar: {detail}",
                response.StatusCode),
            HttpStatusCode.RequestEntityTooLarge => new WebPushException(HttpStatusCode.BadRequest, $"Push-tjenesten {host} siger, at beskeden er for stor.",
                response.StatusCode),
            HttpStatusCode.TooManyRequests => new WebPushException(HttpStatusCode.TooManyRequests,
                $"Push-tjenesten {host} beder appen vente, før den sender mere.", response.StatusCode),
            _ => new WebPushException(response.StatusCode, $"Push-tjenesten {host} svarede {(int)response.StatusCode}: {detail}", response.StatusCode)
        };
    }

    // Alle kald går herigennem, så netværksfejl og timeouts bliver til 502 og 504 (services.md regel 15). Adressen logges aldrig, kun værten.
    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, HttpRequestMessage request, Uri endpoint, CancellationToken cancellationToken)
    {
        try
        {
            return await client.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new WebPushException(HttpStatusCode.BadGateway, $"Kunne ikke forbinde til push-tjenesten {endpoint.Host}: {ex.Message}");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new WebPushException(HttpStatusCode.GatewayTimeout,
                $"Push-tjenesten {endpoint.Host} svarede ikke inden for {client.Timeout.TotalSeconds:0} sekunder. Timeout styres af {TimeoutName}.");
        }
    }
}
