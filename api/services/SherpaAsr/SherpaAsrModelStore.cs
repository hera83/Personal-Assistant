using System.Collections.Concurrent;
using api.Infrastructure.AiAdapters;
using api.Services.SherpaAsr.Dtos;

namespace api.Services.SherpaAsr;

/// <summary>
/// Modellerne til den indbyggede talegenkendelse (singleton): mapperne i app_files/SpeechModels/ og de modeller, der er indlæst i hukommelsen.
/// En model er en udpakket mappe fra sherpa-onnx (se <see cref="SherpaAsrFiles"/>). Mapperne har ingen række pr. fil (samme afvigelse fra
/// files.md som stemmerne til Piper): en model er en model ligesom Ollamas egne, og den aktiverede model står i AiServerModels.
/// Mapper, der starter med punktum, er downloads i gang og Silero VAD (.shared/), og de vises ikke som modeller.
/// </summary>
public sealed class SherpaAsrModelStore(IHostEnvironment environment, IConfiguration configuration, ILogger<SherpaAsrModelStore> logger) : IDisposable
{
    public const string FolderName = "SpeechModels";
    public const string SharedFolderName = ".shared";
    public const string VadFileName = "silero_vad.onnx";

    private readonly ConcurrentDictionary<string, SherpaAsrModel> _loaded = new(StringComparer.Ordinal);
    private readonly SemaphoreSlim _loadLock = new(1, 1);
    private readonly Lock _vadLock = new();
    private SherpaAsrVad? _vad;

    public string Root => Path.Combine(environment.ContentRootPath, "app_files", FolderName);

    public string FolderFor(string model) => Path.Combine(Root, model);

    public string VadPath => Path.Combine(Root, SharedFolderName, VadFileName);

    /// <summary>Sproget, modellerne skriver (Whisper), som ISO 639-1. Appen er dansk, så standarden er dansk.</summary>
    public string Language => configuration["SherpaAsr:Language"] is { Length: > 0 } language ? language : AiSpeech.Language;

    /// <summary>Processortråde pr. model (standard 4, dog højst antallet af kerner).</summary>
    public int Threads => Math.Clamp(configuration.GetValue("SherpaAsr:Threads", Math.Min(4, Environment.ProcessorCount)), 1, Environment.ProcessorCount);

    public bool IsInstalled(string model) => SherpaAsrFiles.IsComplete(FolderFor(model));

    /// <summary>De hentede modeller sorteret efter navn.</summary>
    public List<SherpaAsrModelDto> List()
    {
        if (!Directory.Exists(Root))
        {
            return [];
        }

        return Directory.EnumerateDirectories(Root)
            .Select(Path.GetFileName)
            .OfType<string>()
            .Where(name => !name.StartsWith('.'))
            .OrderBy(name => name, StringComparer.Ordinal)
            .Select(name => (Name: name, Files: SherpaAsrFiles.Detect(FolderFor(name))))
            .Where(x => x.Files is not null)
            .Select(x => new SherpaAsrModelDto
            {
                Name = x.Name,
                Kind = x.Files!.Kind.ToString().ToLowerInvariant(),
                SizeBytes = FolderSize(FolderFor(x.Name)),
                Quantization = x.Files.Int8 ? "int8" : "float32",
                UpdatedAt = Directory.GetLastWriteTimeUtc(FolderFor(x.Name))
            })
            .ToList();
    }

    public IReadOnlyCollection<(string Name, long SizeBytes)> LoadedModels =>
        _loaded.Values.OrderBy(x => x.Name, StringComparer.Ordinal).Select(x => (x.Name, x.SizeBytes)).ToList();

    /// <summary>Modellen indlæst i hukommelsen. Første gang tager det 3-8 s (spiket).</summary>
    public async Task<(SherpaAsrModel Model, bool LoadedNow)> GetAsync(string name, CancellationToken cancellationToken)
    {
        if (_loaded.TryGetValue(name, out var loaded))
        {
            return (loaded, false);
        }

        await _loadLock.WaitAsync(cancellationToken);
        try
        {
            if (_loaded.TryGetValue(name, out loaded))
            {
                return (loaded, false);
            }

            var folder = FolderFor(name);
            if (!SherpaAsrFiles.IsComplete(folder))
            {
                throw new SherpaAsrException(System.Net.HttpStatusCode.NotFound, $"Modellen {name} er ikke hentet. Hent den under serverens modeller.");
            }

            var model = await Task.Run(() => SherpaAsrModel.Load(name, folder, Language, Threads), cancellationToken);
            _loaded[name] = model;
            logger.LogInformation("Speech recognition model {Model} ({Kind}) loaded in {Seconds:0.0} s with {Threads} threads", name, model.Kind, model.LoadSeconds, Threads);
            return (model, true);
        }
        finally
        {
            _loadLock.Release();
        }
    }

    /// <summary>Silero VAD, når filen er hentet (sammen med den første model). null ellers, og så skrives al lyd ned uden at tjekke for tale.</summary>
    public SherpaAsrVad? GetVad()
    {
        lock (_vadLock)
        {
            if (_vad is not null)
            {
                return _vad;
            }

            if (!File.Exists(VadPath))
            {
                return null;
            }

            _vad = new SherpaAsrVad(VadPath);
            return _vad;
        }
    }

    public Task UnloadAsync(string name)
    {
        if (_loaded.TryRemove(name, out var model))
        {
            model.Dispose();
        }

        return Task.CompletedTask;
    }

    /// <summary>Fjerner modellen fra hukommelsen og sletter mappen. false, hvis den ikke var hentet.</summary>
    public async Task<bool> DeleteAsync(string name)
    {
        await UnloadAsync(name);
        var folder = FolderFor(name);
        if (!Directory.Exists(folder))
        {
            return false;
        }

        Directory.Delete(folder, recursive: true);
        return true;
    }

    private static long FolderSize(string folder) =>
        Directory.GetFiles(folder, "*", SearchOption.AllDirectories).Sum(x => new FileInfo(x).Length);

    public void Dispose()
    {
        foreach (var model in _loaded.Values)
        {
            model.Dispose();
        }

        _loaded.Clear();
        _vad?.Dispose();
        _loadLock.Dispose();
    }
}
