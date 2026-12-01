using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using api.Services.WebPage.Dtos.Pages;
using api.Services.WebPage.Interfaces;

namespace api.Services.WebPage;

/// <summary>
/// Læs webside: henter en offentlig webside og gør den til læsbar tekst (light pattern med HTTP uden fast BaseAddress, fordi adressen
/// kommer fra sprogmodellen, se afvigelsen i api/.claude/CLAUDE.md). Beskyttelsen mod SSRF:
/// - kun http og https uden brugernavn og adgangskode, og navne og IP-adresser i det lokale net afvises med det samme
/// - den navngivne klient HttpClientName forbinder kun til offentlige adresser (PublicAddressConnector), også efter DNS-opslaget
/// - omdirigeringer følges i hånden (højst MaxRedirects), og hver ny adresse tjekkes igen
/// - ingen cookies og ingen proxy, en grænse for tiden (WebPage:TimeoutSeconds) og for størrelsen (WebPage:MaxBytes).
/// </summary>
public partial class WebPageService(IHttpClientFactory httpClientFactory, IConfiguration configuration) : IWebPageService
{
    public const string HttpClientName = "WebPage";
    public const int MaxRedirects = 5;

    /// <summary>Så meget tekst gemmes højst fra en side. Værktøjet giver modellen den i bidder.</summary>
    public const int MaxTextChars = 200_000;

    private const string UserAgent = "PersonligAssistent/1.0";

    static WebPageService() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    private int TimeoutSeconds => Math.Clamp(configuration.GetValue("WebPage:TimeoutSeconds", 15), 1, 120);

    private long MaxBytes => Math.Clamp(configuration.GetValue("WebPage:MaxBytes", 2_000_000L), 10_000L, 20_000_000L);

    public async Task<WebPageDto> FetchAsync(string url, CancellationToken cancellationToken = default)
    {
        var uri = Validate(url);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(TimeoutSeconds));
        var client = httpClientFactory.CreateClient(HttpClientName);
        client.Timeout = Timeout.InfiniteTimeSpan;
        try
        {
            for (var redirects = 0; ; redirects++)
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, uri);
                request.Headers.UserAgent.ParseAdd(UserAgent);
                request.Headers.Accept.ParseAdd("text/html,application/xhtml+xml,text/plain;q=0.9,*/*;q=0.5");
                request.Headers.AcceptLanguage.ParseAdd("da,en;q=0.8");
                using var response = await SendAsync(client, request, uri, timeout.Token);
                if ((int)response.StatusCode is >= 300 and < 400)
                {
                    if (response.Headers.Location is not { } location)
                    {
                        throw new WebPageException(HttpStatusCode.BadGateway, $"Siden {uri.Host} omdirigerer uden en gyldig adresse ({(int)response.StatusCode}).",
                            response.StatusCode);
                    }

                    if (redirects >= MaxRedirects)
                    {
                        throw new WebPageException(HttpStatusCode.BadGateway, $"Siden {uri.Host} omdirigerer mere end {MaxRedirects} gange.");
                    }

                    uri = Validate(Resolve(uri, location).ToString());
                    continue;
                }

                EnsureSuccess(response, uri);
                return await ReadAsync(url, uri, response, timeout.Token);
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new WebPageException(HttpStatusCode.GatewayTimeout,
                $"Siden {uri.Host} svarede ikke inden for {TimeoutSeconds} sekunder. Grænsen styres af WebPage:TimeoutSeconds.");
        }
    }

    /// <summary>
    /// En hel http- eller https-adresse uden brugernavn og adgangskode. Navne og IP-adresser, der altid er lokale, afvises med det samme,
    /// også i en omdirigering. Andre navne tjekkes, når der forbindes (PublicAddressConnector).
    /// </summary>
    public static Uri Validate(string url)
    {
        if (string.IsNullOrWhiteSpace(url) || url.Length > 2000 || !Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) || string.IsNullOrEmpty(uri.Host))
        {
            throw new WebPageException(HttpStatusCode.BadRequest, "Adressen skal være en hel http- eller https-adresse, fx https://www.dr.dk/nyheder.");
        }

        if (!string.IsNullOrEmpty(uri.UserInfo))
        {
            throw new WebPageException(HttpStatusCode.BadRequest, "Adressen må ikke indeholde brugernavn eller adgangskode.");
        }

        var host = uri.IdnHost.TrimEnd('.');
        if (host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || LocalSuffix().IsMatch(host) ||
            (IPAddress.TryParse(host.Trim('[', ']'), out var address) && !PublicAddress.IsPublic(address)))
        {
            throw PublicAddressConnector.BlockedException(uri.Host);
        }

        return uri;
    }

    /// <summary>
    /// Adressen i en omdirigering ud fra siden, der omdirigerer. En sti som "/ny" er altid relativ: på Linux kan Uri ellers læse den
    /// som en fil (file:///ny), og så ville en almindelig omdirigering blive afvist.
    /// </summary>
    private static Uri Resolve(Uri current, Uri location) =>
        location is { IsAbsoluteUri: true, IsFile: true } && location.OriginalString.StartsWith('/')
            ? new Uri(current, new Uri(location.OriginalString, UriKind.Relative))
            : new Uri(current, location);

    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, HttpRequestMessage request, Uri uri, CancellationToken cancellationToken)
    {
        try
        {
            return await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        }
        catch (HttpRequestException ex) when (Blocked(ex) is { } blocked)
        {
            throw blocked;
        }
        catch (HttpRequestException ex)
        {
            throw new WebPageException(HttpStatusCode.BadGateway, $"Kunne ikke hente siden fra {uri.Host}: {ex.Message}");
        }
    }

    /// <summary>En spærret adresse fra PublicAddressConnector ligger inde i HttpRequestException.</summary>
    private static WebPageException? Blocked(Exception exception)
    {
        for (var current = exception.InnerException; current is not null; current = current.InnerException)
        {
            if (current is WebPageException blocked)
            {
                return blocked;
            }
        }

        return null;
    }

    private static void EnsureSuccess(HttpResponseMessage response, Uri uri)
    {
        var code = (int)response.StatusCode;
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        throw code switch
        {
            404 or 410 => new WebPageException(HttpStatusCode.NotFound, $"Siden {uri} findes ikke ({code}).", response.StatusCode),
            401 or 403 => new WebPageException(HttpStatusCode.Forbidden, $"Siden på {uri.Host} kræver login eller afviser appen ({code}).", response.StatusCode),
            429 => new WebPageException(HttpStatusCode.TooManyRequests, $"{uri.Host} afviser for mange forespørgsler (429). Prøv igen senere.", response.StatusCode),
            >= 500 => new WebPageException(HttpStatusCode.BadGateway, $"Siden på {uri.Host} svarede med en fejl ({code}).", response.StatusCode),
            _ => new WebPageException(response.StatusCode, $"Siden på {uri.Host} svarede {code}.", response.StatusCode)
        };
    }

    private async Task<WebPageDto> ReadAsync(string requestedUrl, Uri uri, HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var mediaType = response.Content.Headers.ContentType?.MediaType?.ToLowerInvariant() ?? "text/html";
        var isHtml = mediaType is "text/html" or "application/xhtml+xml";
        if (!isHtml && !mediaType.StartsWith("text/", StringComparison.Ordinal) && mediaType is not ("application/json" or "application/xml"))
        {
            throw new WebPageException(HttpStatusCode.UnsupportedMediaType, $"Siden er ikke tekst eller HTML ({mediaType}) og kan ikke læses.");
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var (bytes, truncated) = await ReadLimitedAsync(stream, MaxBytes, cancellationToken);
        var content = EncodingOf(response.Content.Headers.ContentType?.CharSet, bytes, isHtml).GetString(bytes).TrimStart('\uFEFF');
        string? title = null;
        string text;
        if (isHtml)
        {
            (title, text) = HtmlText.Convert(content);
        }
        else
        {
            text = content.Trim();
        }

        if (text.Length > MaxTextChars)
        {
            text = text[..MaxTextChars];
            truncated = true;
        }

        return new WebPageDto
        {
            Url = requestedUrl.Trim(),
            FinalUrl = uri.ToString(),
            Title = title,
            Text = text,
            ContentType = mediaType,
            Truncated = truncated
        };
    }

    /// <summary>Læser højst maxBytes. Er der mere, er siden afkortet.</summary>
    private static async Task<(byte[] Bytes, bool Truncated)> ReadLimitedAsync(Stream stream, long maxBytes, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        while (buffer.Length < maxBytes)
        {
            var read = await stream.ReadAsync(chunk.AsMemory(0, (int)Math.Min(chunk.Length, maxBytes - buffer.Length)), cancellationToken);
            if (read == 0)
            {
                return (buffer.ToArray(), false);
            }

            buffer.Write(chunk, 0, read);
        }

        var more = await stream.ReadAsync(chunk.AsMemory(0, 1), cancellationToken) > 0;
        return (buffer.ToArray(), more);
    }

    /// <summary>Tegnsættet fra headeren, ellers fra HTML'ens meta-tag, ellers UTF-8.</summary>
    private static Encoding EncodingOf(string? charset, byte[] bytes, bool isHtml)
    {
        if (string.IsNullOrWhiteSpace(charset) && isHtml)
        {
            var head = Encoding.ASCII.GetString(bytes, 0, Math.Min(bytes.Length, 4096));
            charset = MetaCharset().Match(head) is { Success: true } match ? match.Groups["charset"].Value : null;
        }

        try
        {
            return string.IsNullOrWhiteSpace(charset) ? Encoding.UTF8 : Encoding.GetEncoding(charset.Trim().Trim('"', '\''));
        }
        catch (ArgumentException)
        {
            return Encoding.UTF8;
        }
    }

    [GeneratedRegex(@"<meta[^>]+charset\s*=\s*[""']?(?<charset>[A-Za-z0-9_\-]+)", RegexOptions.IgnoreCase)]
    private static partial Regex MetaCharset();

    /// <summary>Navne, der kun findes i det lokale net.</summary>
    [GeneratedRegex(@"\.(localhost|local|lan|internal|intranet|home|corp|home\.arpa)$", RegexOptions.IgnoreCase)]
    private static partial Regex LocalSuffix();
}
