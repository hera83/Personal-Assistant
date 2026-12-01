using System.Diagnostics;
using System.Formats.Tar;
using System.Net;
using System.Runtime.CompilerServices;
using api.Infrastructure.AiAdapters.Dtos;
using ICSharpCode.SharpZipLib.BZip2;

namespace api.Services.Piper;

public partial class PiperService
{
    /// <summary>Den navngivne klient, der henter stemmerne. Den følger GitHubs omdirigering til filen (se Program.cs).</summary>
    public const string DownloadClientName = "PiperVoices";

    /// <summary>sherpa-onnx' udgave af Piper-stemmerne. {voice} er stemmens navn, som er tjekket mod Pipers mønster.</summary>
    public const string DefaultDownloadUrl = "https://github.com/k2-fsa/sherpa-onnx/releases/download/tts-models/vits-piper-{voice}.tar.bz2";

    private const long DefaultMaxDownloadBytes = 300_000_000;

    /// <summary>
    /// Henter (eller henter igen) en stemme: tar.bz2 med modellen, tokens.txt og espeak-ng-data, som pakkes ud i .NET
    /// (SharpZipLib til bzip2 og System.Formats.Tar til tar), så der ikke skal bruges eksterne værktøjer. Downloaden ligger i en
    /// mappe, der starter med punktum, og stemmen flyttes først på plads, når den er pakket ud og har alle tre dele.
    /// </summary>
    public async IAsyncEnumerable<AiModelProgressDto> PullModelAsync(AiServerConnection connection, string model,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var voice = ValidName(model);
        var url = DownloadUrl(voice);
        var maxBytes = Math.Max(1_000_000, configuration.GetValue("Piper:MaxDownloadBytes", DefaultMaxDownloadBytes));
        Directory.CreateDirectory(voices.Root);
        var work = Path.Combine(voices.Root, $".download-{Guid.NewGuid():N}");
        Directory.CreateDirectory(work);
        try
        {
            var archive = Path.Combine(work, "voice.tar.bz2");
            using var client = httpClientFactory.CreateClient(DownloadClientName);
            using var response = await SendAsync(client, url, voice, cancellationToken);
            var total = response.Content.Headers.ContentLength;
            if (total > maxBytes)
            {
                throw TooLarge(voice, maxBytes);
            }

            yield return new AiModelProgressDto { Status = "downloading", CompletedBytes = 0, TotalBytes = total };

            long completed = 0;
            await using (var source = await response.Content.ReadAsStreamAsync(cancellationToken))
            await using (var file = File.Create(archive))
            {
                var buffer = new byte[81920];
                var sinceReport = Stopwatch.StartNew();
                int read;
                while ((read = await ReadAsync(source, buffer, voice, cancellationToken)) > 0)
                {
                    completed += read;
                    if (completed > maxBytes)
                    {
                        throw TooLarge(voice, maxBytes);
                    }

                    await file.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                    if (sinceReport.ElapsedMilliseconds >= 250)
                    {
                        sinceReport.Restart();
                        yield return new AiModelProgressDto { Status = "downloading", CompletedBytes = completed, TotalBytes = total };
                    }
                }
            }

            yield return new AiModelProgressDto { Status = "extracting", CompletedBytes = completed, TotalBytes = total ?? completed };
            var extracted = Path.Combine(work, "extracted");
            await ExtractAsync(archive, extracted, voice, cancellationToken);
            var folder = FindVoiceFolder(extracted)
                         ?? throw new PiperException(HttpStatusCode.BadGateway,
                             $"Stemmen {voice} mangler modellen (.onnx), {PiperVoiceStore.TokensFile} eller {PiperVoiceStore.EspeakFolder}.");

            // En stemme, der hentes igen, erstatter den gamle. Er den indlæst, fjernes den fra hukommelsen først.
            await voices.DeleteAsync(voice);
            Directory.Move(folder, voices.FolderFor(voice));
            logger.LogInformation("Piper voice {Voice} downloaded ({Bytes} bytes)", voice, completed);
            yield return new AiModelProgressDto { Status = "success", CompletedBytes = completed, TotalBytes = total ?? completed, Done = true };
        }
        finally
        {
            TryDeleteFolder(work);
        }
    }

    private Uri DownloadUrl(string voice)
    {
        var template = configuration["Piper:VoiceDownloadUrl"];
        if (string.IsNullOrWhiteSpace(template))
        {
            template = DefaultDownloadUrl;
        }

        return Uri.TryCreate(template.Replace("{voice}", voice, StringComparison.Ordinal), UriKind.Absolute, out var url) && url.Scheme == Uri.UriSchemeHttps
            ? url
            : throw new PiperException(HttpStatusCode.InternalServerError, "Piper:VoiceDownloadUrl skal være en https-adresse med {voice}.");
    }

    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, Uri url, string voice, CancellationToken cancellationToken)
    {
        HttpResponseMessage response;
        try
        {
            response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new PiperException(HttpStatusCode.BadGateway, $"Kunne ikke hente stemmen {voice} fra {url.Host}: {ex.Message}");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new PiperException(HttpStatusCode.GatewayTimeout, $"Det tog for lang tid at hente stemmen {voice} fra {url.Host}.");
        }

        if (response.IsSuccessStatusCode)
        {
            return response;
        }

        var status = response.StatusCode;
        response.Dispose();
        throw status == HttpStatusCode.NotFound
            ? new PiperException(HttpStatusCode.NotFound, $"Stemmen {voice} findes ikke hos sherpa-onnx. Navnet skal være som i Pipers liste over stemmer.", status)
            : new PiperException(HttpStatusCode.BadGateway, $"{url.Host} svarede {(int)status}, da stemmen {voice} skulle hentes.", status);
    }

    private static async Task<int> ReadAsync(Stream source, byte[] buffer, string voice, CancellationToken cancellationToken)
    {
        try
        {
            return await source.ReadAsync(buffer, cancellationToken);
        }
        catch (Exception ex) when (ex is IOException or HttpRequestException)
        {
            throw new PiperException(HttpStatusCode.BadGateway, $"Forbindelsen forsvandt, mens stemmen {voice} blev hentet: {ex.Message}");
        }
    }

    private static async Task ExtractAsync(string archive, string target, string voice, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(target);
        try
        {
            await using var input = File.OpenRead(archive);
            await using var bzip2 = new BZip2InputStream(input);
            await TarFile.ExtractToDirectoryAsync(bzip2, target, overwriteFiles: true, cancellationToken);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or ICSharpCode.SharpZipLib.SharpZipBaseException)
        {
            throw new PiperException(HttpStatusCode.BadGateway, $"Stemmen {voice} kunne ikke pakkes ud: {ex.Message}");
        }
    }

    /// <summary>Mappen med stemmen i det udpakkede: roden eller den eneste mappe i den (fx vits-piper-da_DK-talesyntese-medium).</summary>
    private static string? FindVoiceFolder(string extracted)
    {
        if (PiperVoiceStore.IsComplete(extracted))
        {
            return extracted;
        }

        var folders = Directory.GetDirectories(extracted);
        return folders.Length == 1 && PiperVoiceStore.IsComplete(folders[0]) ? folders[0] : null;
    }

    private static PiperException TooLarge(string voice, long maxBytes) =>
        new(HttpStatusCode.BadGateway, $"Stemmen {voice} er større end Piper:MaxDownloadBytes ({maxBytes} bytes).");

    private void TryDeleteFolder(string folder)
    {
        try
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
        catch (IOException ex)
        {
            logger.LogWarning(ex, "Could not delete the Piper download folder {Folder}", folder);
        }
    }
}
