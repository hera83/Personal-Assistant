using System.Diagnostics;
using SherpaOnnx;
using tale.Audio;

namespace tale.Services;

/// <summary>
/// Piper-stemmen da_DK-talesyntese-medium via sherpa-onnx på laptoppens CPU. Måler dansk tale ud (kvalitet via rundtur og hastighed)
/// uden at installere en server. I appen skal tale ud komme fra en tilmeldt tale-server (step 12), ikke fra denne klasse.
/// </summary>
public sealed class PiperTts(DataPaths paths, IConfiguration configuration, IHttpClientFactory httpClientFactory, ILogger<PiperTts> logger) : IDisposable
{
    private readonly SemaphoreSlim _lock = new(1, 1);
    private OfflineTts? _tts;

    public string ModelFolder => Path.Combine(paths.Models, configuration["Piper:ModelFolder"]!);

    /// <summary>
    /// espeak-ng (sherpa-onnx' fonemisering) kan ikke åbne sine data i en sti med mellemrum på Windows.
    /// Ligger modellen sådan et sted, så kopieres den én gang til en mappe uden mellemrum under %LOCALAPPDATA%.
    /// </summary>
    private string RuntimeFolder()
    {
        if (!ModelFolder.Contains(' '))
        {
            return ModelFolder;
        }

        var target = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "tale-spike", Path.GetFileName(ModelFolder));
        if (!Directory.Exists(target))
        {
            foreach (var file in Directory.EnumerateFiles(ModelFolder, "*", SearchOption.AllDirectories))
            {
                var destination = Path.Combine(target, Path.GetRelativePath(ModelFolder, file));
                Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                File.Copy(file, destination, overwrite: true);
            }
        }

        return target;
    }

    public async Task EnsureModelAsync(CancellationToken ct)
    {
        if (Directory.Exists(ModelFolder))
        {
            return;
        }

        var http = httpClientFactory.CreateClient();
        http.Timeout = TimeSpan.FromMinutes(10);
        var archive = Path.Combine(paths.Models, "piper-da.tar.bz2");
        await using (var file = File.Create(archive))
        await using (var download = await http.GetStreamAsync(configuration["Piper:ModelUrl"], ct))
        {
            await download.CopyToAsync(file, ct);
        }

        // tar.bz2 pakkes ud i .NET (SharpZipLib til bzip2, System.Formats.Tar til tar), så der ikke skal bruges eksterne værktøjer.
        await using (var input = File.OpenRead(archive))
        await using (var bzip2 = new ICSharpCode.SharpZipLib.BZip2.BZip2InputStream(input))
        {
            await System.Formats.Tar.TarFile.ExtractToDirectoryAsync(bzip2, paths.Models, overwriteFiles: true, ct);
        }

        File.Delete(archive);
        if (!Directory.Exists(ModelFolder))
        {
            throw new InvalidOperationException("Piper-modellen kunne ikke pakkes ud.");
        }
    }

    public async Task<(PcmAudio Audio, double Seconds)> SynthesizeAsync(string text, CancellationToken ct = default)
    {
        await EnsureModelAsync(ct);
        await _lock.WaitAsync(ct);
        try
        {
            _tts ??= Create();
            var sw = Stopwatch.StartNew();
            var generated = _tts.Generate(text, 1.0f, 0);
            sw.Stop();
            return (PcmAudio.FromFloat(generated.Samples, generated.SampleRate), sw.Elapsed.TotalSeconds);
        }
        finally
        {
            _lock.Release();
        }
    }

    private OfflineTts Create()
    {
        var folder = RuntimeFolder();
        var onnx = Directory.GetFiles(folder, "*.onnx").Single();
        var config = new OfflineTtsConfig();
        config.Model.Vits.Model = onnx;
        config.Model.Vits.Tokens = Path.Combine(folder, "tokens.txt");
        config.Model.Vits.DataDir = Path.Combine(folder, "espeak-ng-data");
        config.Model.Debug = configuration.GetValue("Piper:Debug", 0);
        config.Model.NumThreads = int.Parse(configuration["Piper:Threads"] ?? "4");
        config.Model.Provider = "cpu";
        config.MaxNumSentences = 1;
        logger.LogInformation("Piper indlæst fra {Model}", onnx);
        return new OfflineTts(config);
    }

    public void Dispose() => _tts?.Dispose();
}
