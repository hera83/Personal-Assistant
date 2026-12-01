using System.Diagnostics;
using System.Formats.Tar;
using System.Net;
using System.Runtime.CompilerServices;
using api.Infrastructure.AiAdapters.Dtos;
using ICSharpCode.SharpZipLib.BZip2;

namespace api.Services.SherpaAsr;

public partial class SherpaAsrService
{
    /// <summary>Den navngivne klient, der henter modellerne. Den følger GitHubs omdirigering til filen (se Program.cs).</summary>
    public const string DownloadClientName = "SherpaAsrModels";

    /// <summary>sherpa-onnx' udgivelse af modeller til talegenkendelse. {model} er navnet, fx sherpa-onnx-whisper-turbo.</summary>
    public const string DefaultDownloadUrl = "https://github.com/k2-fsa/sherpa-onnx/releases/download/asr-models/{model}.tar.bz2";

    /// <summary>Silero VAD fra samme udgivelse (ca. 1 MB). Hentes sammen med den første model.</summary>
    public const string DefaultVadDownloadUrl = "https://github.com/k2-fsa/sherpa-onnx/releases/download/asr-models/silero_vad.onnx";

    private const long DefaultMaxDownloadBytes = 2_500_000_000;
    private const long MaxVadBytes = 20_000_000;

    /// <summary>
    /// Henter (eller henter igen) en model: tar.bz2 fra sherpa-onnx, som pakkes ud i .NET (SharpZipLib til bzip2 og System.Formats.Tar til tar),
    /// så der ikke skal bruges eksterne værktøjer. Downloaden ligger i en mappe, der starter med punktum, og modellen flyttes først på plads,
    /// når den er pakket ud og har filerne til en af typerne. Overflødige filer (float32, når der er int8, og test_wavs) slettes.
    /// Silero VAD hentes med, hvis den mangler.
    /// </summary>
    public async IAsyncEnumerable<AiModelProgressDto> PullModelAsync(AiServerConnection connection, string model,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var name = ValidName(model);
        var url = DownloadUrl("SherpaAsr:ModelDownloadUrl", DefaultDownloadUrl, name);
        var maxBytes = Math.Max(10_000_000, configuration.GetValue("SherpaAsr:MaxDownloadBytes", DefaultMaxDownloadBytes));
        Directory.CreateDirectory(models.Root);
        var work = Path.Combine(models.Root, $".download-{Guid.NewGuid():N}");
        Directory.CreateDirectory(work);
        try
        {
            if (!File.Exists(models.VadPath))
            {
                yield return new AiModelProgressDto { Status = "downloading", CompletedBytes = 0, TotalBytes = null };
                await DownloadVadAsync(work, cancellationToken);
            }

            var archive = Path.Combine(work, "model.tar.bz2");
            using var client = httpClientFactory.CreateClient(DownloadClientName);
            using var response = await SendAsync(client, url, name, cancellationToken);
            var total = response.Content.Headers.ContentLength;
            if (total > maxBytes)
            {
                throw TooLarge(name, maxBytes);
            }

            yield return new AiModelProgressDto { Status = "downloading", CompletedBytes = 0, TotalBytes = total };

            long completed = 0;
            await using (var source = await response.Content.ReadAsStreamAsync(cancellationToken))
            await using (var file = File.Create(archive))
            {
                var buffer = new byte[81920];
                var sinceReport = Stopwatch.StartNew();
                int read;
                while ((read = await ReadAsync(source, buffer, name, cancellationToken)) > 0)
                {
                    completed += read;
                    if (completed > maxBytes)
                    {
                        throw TooLarge(name, maxBytes);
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
            await ExtractAsync(archive, extracted, name, cancellationToken);
            var folder = FindModelFolder(extracted)
                         ?? throw new SherpaAsrException(HttpStatusCode.BadGateway,
                             $"Modellen {name} har ikke filerne til en model, den indbyggede talegenkendelse kan bruge (Whisper, Parakeet, Qwen3-ASR eller Omnilingual).");
            Prune(folder);

            // En model, der hentes igen, erstatter den gamle. Er den indlæst, fjernes den fra hukommelsen først.
            await models.DeleteAsync(name);
            Directory.Move(folder, models.FolderFor(name));
            logger.LogInformation("Speech recognition model {Model} downloaded ({Bytes} bytes)", name, completed);
            yield return new AiModelProgressDto { Status = "success", CompletedBytes = completed, TotalBytes = total ?? completed, Done = true };
        }
        finally
        {
            TryDeleteFolder(work);
        }
    }

    private async Task DownloadVadAsync(string work, CancellationToken cancellationToken)
    {
        var url = DownloadUrl("SherpaAsr:VadDownloadUrl", DefaultVadDownloadUrl, string.Empty);
        using var client = httpClientFactory.CreateClient(DownloadClientName);
        using var response = await SendAsync(client, url, "Silero VAD", cancellationToken);
        if (response.Content.Headers.ContentLength > MaxVadBytes)
        {
            throw TooLarge("Silero VAD", MaxVadBytes);
        }

        var temporary = Path.Combine(work, SherpaAsrModelStore.VadFileName);
        await using (var source = await response.Content.ReadAsStreamAsync(cancellationToken))
        await using (var file = File.Create(temporary))
        {
            var buffer = new byte[81920];
            long completed = 0;
            int read;
            while ((read = await ReadAsync(source, buffer, "Silero VAD", cancellationToken)) > 0)
            {
                completed += read;
                if (completed > MaxVadBytes)
                {
                    throw TooLarge("Silero VAD", MaxVadBytes);
                }

                await file.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
            }
        }

        Directory.CreateDirectory(Path.GetDirectoryName(models.VadPath)!);
        File.Move(temporary, models.VadPath, overwrite: true);
    }

    private Uri DownloadUrl(string key, string fallback, string model)
    {
        var template = configuration[key];
        if (string.IsNullOrWhiteSpace(template))
        {
            template = fallback;
        }

        return Uri.TryCreate(template.Replace("{model}", model, StringComparison.Ordinal), UriKind.Absolute, out var url) && url.Scheme == Uri.UriSchemeHttps
            ? url
            : throw new SherpaAsrException(HttpStatusCode.InternalServerError, $"{key} skal være en https-adresse.");
    }

    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, Uri url, string what, CancellationToken cancellationToken)
    {
        HttpResponseMessage response;
        try
        {
            response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new SherpaAsrException(HttpStatusCode.BadGateway, $"Kunne ikke hente {what} fra {url.Host}: {ex.Message}");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new SherpaAsrException(HttpStatusCode.GatewayTimeout, $"Det tog for lang tid at hente {what} fra {url.Host}.");
        }

        if (response.IsSuccessStatusCode)
        {
            return response;
        }

        var status = response.StatusCode;
        response.Dispose();
        throw status == HttpStatusCode.NotFound
            ? new SherpaAsrException(HttpStatusCode.NotFound, $"{what} findes ikke hos sherpa-onnx. Navnet skal være som i udgivelsen asr-models, fx sherpa-onnx-whisper-turbo.", status)
            : new SherpaAsrException(HttpStatusCode.BadGateway, $"{url.Host} svarede {(int)status}, da {what} skulle hentes.", status);
    }

    private static async Task<int> ReadAsync(Stream source, byte[] buffer, string what, CancellationToken cancellationToken)
    {
        try
        {
            return await source.ReadAsync(buffer, cancellationToken);
        }
        catch (Exception ex) when (ex is IOException or HttpRequestException)
        {
            throw new SherpaAsrException(HttpStatusCode.BadGateway, $"Forbindelsen forsvandt, mens {what} blev hentet: {ex.Message}");
        }
    }

    private static async Task ExtractAsync(string archive, string target, string model, CancellationToken cancellationToken)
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
            throw new SherpaAsrException(HttpStatusCode.BadGateway, $"Modellen {model} kunne ikke pakkes ud: {ex.Message}");
        }
    }

    /// <summary>
    /// Mappen med modellen i det udpakkede: arkivet har som regel én mappe (fx sherpa-onnx-whisper-turbo) uden filer ved siden af, så
    /// den går vi ned i. Modellens egne undermapper (Qwen3's tokenizer) hører til modellen, fordi mappen har filer.
    /// </summary>
    private static string? FindModelFolder(string extracted)
    {
        var folder = extracted;
        while (Directory.GetFiles(folder).Length == 0 && Directory.GetDirectories(folder) is [var only])
        {
            folder = only;
        }

        return SherpaAsrFiles.IsComplete(folder) ? folder : null;
    }

    /// <summary>Sletter det, modellen ikke bruger: test_wavs og float32-filer, når int8-filen findes ved siden af.</summary>
    private static void Prune(string folder)
    {
        foreach (var testFolder in Directory.GetDirectories(folder, "test_wavs", SearchOption.AllDirectories))
        {
            Directory.Delete(testFolder, recursive: true);
        }

        foreach (var file in Directory.GetFiles(folder, "*.int8.onnx", SearchOption.AllDirectories))
        {
            var stem = file[..^".int8.onnx".Length];
            foreach (var float32 in new[] { stem + ".onnx", stem + ".weights" })
            {
                if (File.Exists(float32))
                {
                    File.Delete(float32);
                }
            }
        }
    }

    private static SherpaAsrException TooLarge(string what, long maxBytes) =>
        new(HttpStatusCode.BadGateway, $"{what} er større end SherpaAsr:MaxDownloadBytes ({maxBytes} bytes).");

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
            logger.LogWarning(ex, "Could not delete the speech recognition download folder {Folder}", folder);
        }
    }
}
