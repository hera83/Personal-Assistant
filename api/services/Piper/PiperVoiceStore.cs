using System.Collections.Concurrent;
using System.Net;
using api.Services.Piper.Dtos;
using SherpaOnnx;

namespace api.Services.Piper;

/// <summary>
/// Stemmerne til den indbyggede Piper (singleton): mapperne i app_files/Voices/ og de stemmer, der er indlæst i hukommelsen.
/// En stemme er en udpakket mappe fra sherpa-onnx med modellen (.onnx), tokens.txt og espeak-ng-data/.
/// Mapperne har ingen række pr. fil (afvigelsen fra files.md står i api/.claude/CLAUDE.md): en stemme er en model ligesom
/// Ollamas egne, og den aktiverede stemme står i AiServerModels.
/// </summary>
public sealed class PiperVoiceStore(IHostEnvironment environment, IConfiguration configuration, ILogger<PiperVoiceStore> logger) : IAsyncDisposable
{
    public const string FolderName = "Voices";
    public const string TokensFile = "tokens.txt";
    public const string EspeakFolder = "espeak-ng-data";

    private readonly ConcurrentDictionary<string, PiperVoice> _loaded = new(StringComparer.Ordinal);
    private readonly SemaphoreSlim _loadLock = new(1, 1);

    public string Root => Path.Combine(environment.ContentRootPath, "app_files", FolderName);

    public string FolderFor(string voice) => Path.Combine(Root, voice);

    /// <summary>Stemmen er hentet og har alle tre dele (én model, tokens og espeak-ng-data).</summary>
    public bool IsInstalled(string voice) => IsComplete(FolderFor(voice));

    public static bool IsComplete(string folder) =>
        Directory.Exists(folder) &&
        Directory.GetFiles(folder, "*.onnx").Length == 1 &&
        File.Exists(Path.Combine(folder, TokensFile)) &&
        Directory.Exists(Path.Combine(folder, EspeakFolder));

    /// <summary>De hentede stemmer sorteret efter navn. Mapper, der starter med punktum, er downloads i gang.</summary>
    public List<PiperVoiceDto> List()
    {
        if (!Directory.Exists(Root))
        {
            return [];
        }

        return Directory.EnumerateDirectories(Root)
            .Select(Path.GetFileName)
            .OfType<string>()
            .Where(name => !name.StartsWith('.') && IsInstalled(name))
            .OrderBy(name => name, StringComparer.Ordinal)
            .Select(name =>
            {
                var folder = FolderFor(name);
                return new PiperVoiceDto
                {
                    Name = name,
                    SizeBytes = FolderSize(folder),
                    ModelBytes = new FileInfo(Directory.GetFiles(folder, "*.onnx")[0]).Length,
                    UpdatedAt = Directory.GetLastWriteTimeUtc(folder)
                };
            })
            .ToList();
    }

    public IReadOnlyCollection<string> LoadedVoices => _loaded.Keys.Order(StringComparer.Ordinal).ToList();

    /// <summary>Stemmen indlæst i hukommelsen. Første gang tager det et par sekunder (3,5 s i spiket).</summary>
    public async Task<PiperVoice> GetAsync(string voice, CancellationToken cancellationToken)
    {
        if (_loaded.TryGetValue(voice, out var loaded))
        {
            return loaded;
        }

        await _loadLock.WaitAsync(cancellationToken);
        try
        {
            if (_loaded.TryGetValue(voice, out loaded))
            {
                return loaded;
            }

            if (!IsInstalled(voice))
            {
                throw new PiperException(HttpStatusCode.NotFound, $"Stemmen {voice} er ikke hentet. Hent den under serverens modeller.");
            }

            var folder = RuntimeFolder(voice);
            var created = await Task.Run(() => Create(voice, folder), cancellationToken);
            _loaded[voice] = created;
            logger.LogInformation("Piper voice {Voice} loaded ({SampleRate} Hz, {Speakers} speakers)", voice, created.SampleRate, created.Speakers);
            return created;
        }
        finally
        {
            _loadLock.Release();
        }
    }

    /// <summary>Fjerner stemmen fra hukommelsen. En sætning, der er i gang, gøres færdig først.</summary>
    public async Task<bool> UnloadAsync(string voice)
    {
        if (!_loaded.TryRemove(voice, out var loaded))
        {
            return false;
        }

        await loaded.DisposeAsync();
        return true;
    }

    /// <summary>Sletter stemmens mappe (og kopien uden mellemrum på Windows). false, hvis den ikke var hentet.</summary>
    public async Task<bool> DeleteAsync(string voice)
    {
        await UnloadAsync(voice);
        var folder = FolderFor(voice);
        var existed = Directory.Exists(folder);
        if (existed)
        {
            Directory.Delete(folder, recursive: true);
        }

        if (CopyFolderFor(voice) is { } copy && Directory.Exists(copy))
        {
            Directory.Delete(copy, recursive: true);
        }

        return existed;
    }

    private PiperVoice Create(string voice, string folder)
    {
        var config = new OfflineTtsConfig();
        config.Model.Vits.Model = Directory.GetFiles(folder, "*.onnx").Single();
        config.Model.Vits.Tokens = Path.Combine(folder, TokensFile);
        config.Model.Vits.DataDir = Path.Combine(folder, EspeakFolder);
        config.Model.NumThreads = Math.Clamp(configuration.GetValue("Piper:Threads", 4), 1, 16);
        config.Model.Provider = "cpu";
        config.Model.Debug = 0;

        // Svaret deles i sætninger, før det læses op, så hver Generate er én sætning.
        config.MaxNumSentences = 1;
        return new PiperVoice(voice, new OfflineTts(config));
    }

    /// <summary>
    /// espeak-ng (Pipers fonemisering i sherpa-onnx) kan ikke åbne sine data i en sti med mellemrum på Windows (tale-spiket).
    /// Ligger stemmen sådan et sted (fx i OneDrive-mappen under udvikling), kopieres den én gang til en mappe uden mellemrum.
    /// I Docker ligger den i /app/app_files, så der kopieres intet.
    /// </summary>
    private string RuntimeFolder(string voice)
    {
        var folder = FolderFor(voice);
        if (IsSafePath(folder))
        {
            return folder;
        }

        var copy = CopyFolderFor(voice)
                   ?? throw new PiperException(HttpStatusCode.InternalServerError,
                       $"Stemmen kan ikke indlæses fra {Root}, fordi stien har mellemrum, og der findes ingen mappe uden mellemrum at kopiere den til.");
        if (!IsComplete(copy) || FolderSize(copy) != FolderSize(folder))
        {
            if (Directory.Exists(copy))
            {
                Directory.Delete(copy, recursive: true);
            }

            foreach (var file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
            {
                var target = Path.Combine(copy, Path.GetRelativePath(folder, file));
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(file, target, overwrite: true);
            }

            logger.LogInformation("Piper voice {Voice} copied to a folder without spaces for espeak-ng", voice);
        }

        return copy;
    }

    private static string? CopyFolderFor(string voice) =>
        new[] { Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Path.GetTempPath() }
            .Where(x => !string.IsNullOrEmpty(x) && IsSafePath(x))
            .Select(x => Path.Combine(x, "personlig-assistent", "voices", voice))
            .FirstOrDefault();

    private static bool IsSafePath(string path) => path.All(c => c is > ' ' and < (char)127);

    private static long FolderSize(string folder) =>
        Directory.Exists(folder) ? Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).Sum(x => new FileInfo(x).Length) : 0;

    public async ValueTask DisposeAsync()
    {
        foreach (var voice in _loaded.Keys.ToList())
        {
            await UnloadAsync(voice);
        }

        _loadLock.Dispose();
    }
}
