using System.Net;
using System.Text.RegularExpressions;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Services.Piper.Interfaces;
using SherpaOnnx;

namespace api.Services.Piper;

/// <summary>
/// Den indbyggede Piper til tale ud (aiservers.md): Piper-stemmer via sherpa-onnx i api's egen proces på CPU, så der intet ekstra
/// er at installere, hverken på laptoppen eller i Docker (step 12). Servertypen har ingen adresse (RequiresAddress), stemmerne hentes
/// som modeller (PullModelAsync i PiperService.Download.cs) og ligger i app_files/Voices/ (PiperVoiceStore).
/// </summary>
public partial class PiperService(
    PiperVoiceStore voices,
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration,
    ILogger<PiperService> logger) : IPiperService
{
    /// <summary>Den længste tekst, der læses op i ét kald. Samtalen sender én sætning ad gangen.</summary>
    public const int MaxTextLength = 2000;

    public const string Family = "piper";

    // Piper-stemmernes navne er sprog_LAND-navn-kvalitet, fx da_DK-talesyntese-medium (rhasspy/piper, VOICES.md).
    // Navnet bliver en del af adressen, stemmen hentes fra, så kun det mønster er tilladt.
    private static readonly Regex VoiceNamePattern = new(@"^[a-z]{2,3}_[A-Z]{2}-[a-z0-9_]{1,40}-(x_low|low|medium|high)$", RegexOptions.Compiled);

    public string ServerType => AiServerTypes.Piper;

    public string DisplayName => "Indbygget tale (Piper)";

    public bool RequiresAddress => false;

    public AiServerCapabilities Capabilities =>
        AiServerCapabilities.Version | AiServerCapabilities.ListModels | AiServerCapabilities.ModelDetails |
        AiServerCapabilities.LoadedModels | AiServerCapabilities.PullModel | AiServerCapabilities.DeleteModel |
        AiServerCapabilities.UnloadModel | AiServerCapabilities.LoadModel | AiServerCapabilities.TextToSpeech;

    /// <summary>Den indbyggede server har ingen adresse, så Find automatisk finder den aldrig.</summary>
    public Task<AiServerProbeDto?> ProbeAsync(AiServerConnection connection, CancellationToken cancellationToken = default) =>
        Task.FromResult<AiServerProbeDto?>(null);

    public Task<AiServerInfoDto> GetInfoAsync(AiServerConnection connection, CancellationToken cancellationToken = default) =>
        Task.FromResult(new AiServerInfoDto
        {
            Version = $"sherpa-onnx {typeof(OfflineTts).Assembly.GetName().Version?.ToString(3)}",
            ModelCount = voices.List().Count
        });

    public Task<List<AiModelDto>> ListModelsAsync(AiServerConnection connection, CancellationToken cancellationToken = default) =>
        Task.FromResult(voices.List().Select(x => new AiModelDto
        {
            Name = x.Name,
            SizeBytes = x.SizeBytes,
            Family = Family,
            Quantization = Quality(x.Name),
            ModifiedAt = x.UpdatedAt,
            Capabilities = [AiModelCapabilities.Speech]
        }).ToList());

    public Task<AiModelDetailsDto> GetModelDetailsAsync(AiServerConnection connection, string model, CancellationToken cancellationToken = default)
    {
        var voice = ValidName(model);
        if (!voices.IsInstalled(voice))
        {
            throw NotInstalled(voice);
        }

        return Task.FromResult(new AiModelDetailsDto
        {
            Name = voice,
            Capabilities = [AiModelCapabilities.Speech],
            Family = Family,
            Quantization = Quality(voice)
        });
    }

    /// <summary>Stemmerne i hukommelsen. De ligger i RAM og ikke i VRAM, så SizeVramBytes er ikke sat.</summary>
    public Task<List<AiLoadedModelDto>> ListLoadedModelsAsync(AiServerConnection connection, CancellationToken cancellationToken = default)
    {
        var installed = voices.List().ToDictionary(x => x.Name);
        return Task.FromResult(voices.LoadedVoices
            .Select(x => new AiLoadedModelDto { Name = x, SizeBytes = installed.TryGetValue(x, out var voice) ? voice.ModelBytes : null })
            .ToList());
    }

    public IAsyncEnumerable<AiChatChunkDto> ChatStreamAsync(AiServerConnection connection, AiChatRequestDto request, CancellationToken cancellationToken = default) =>
        throw new PiperException(HttpStatusCode.NotImplemented, "Den indbyggede Piper kan kun læse tekst op. Vælg en anden server til samtale.");

    public Task<AiEmbeddingResultDto> EmbedAsync(AiServerConnection connection, AiEmbeddingRequestDto request, CancellationToken cancellationToken = default) =>
        throw new PiperException(HttpStatusCode.NotImplemented, "Den indbyggede Piper kan ikke lave embeddings.");

    public async Task DeleteModelAsync(AiServerConnection connection, string model, CancellationToken cancellationToken = default)
    {
        var voice = ValidName(model);
        if (!await voices.DeleteAsync(voice))
        {
            throw NotInstalled(voice);
        }

        logger.LogInformation("Piper voice {Voice} deleted", voice);
    }

    public async Task UnloadModelAsync(AiServerConnection connection, string model, CancellationToken cancellationToken = default) =>
        await voices.UnloadAsync(ValidName(model));

    /// <summary>Opvarmning: indlæser stemmen, så den første sætning ikke venter på den.</summary>
    public async Task LoadModelAsync(AiServerConnection connection, AiLoadModelRequestDto request, CancellationToken cancellationToken = default) =>
        await voices.GetAsync(ValidName(request.Model), cancellationToken);

    public async Task<AiSpeechResultDto> SynthesizeAsync(AiServerConnection connection, AiSpeechRequestDto request, CancellationToken cancellationToken = default)
    {
        var voice = await voices.GetAsync(ValidName(request.Model), cancellationToken);
        var text = request.Text.Trim();
        if (text.Length == 0)
        {
            return new AiSpeechResultDto { SampleRate = voice.SampleRate };
        }

        if (text.Length > MaxTextLength)
        {
            throw new PiperException(HttpStatusCode.BadRequest, $"Teksten må højst være {MaxTextLength} tegn i ét kald.");
        }

        var speaker = Math.Clamp(request.Speaker ?? 0, 0, voice.Speakers - 1);
        var speed = (float)Math.Clamp(request.Speed ?? 1.0, 0.5, 2.0);
        return await voice.SynthesizeAsync(text, speaker, speed, cancellationToken);
    }

    /// <summary>Navnet uden mellemrum, når det følger Pipers mønster. Ellers 400.</summary>
    public static string ValidName(string model)
    {
        var name = model.Trim();
        return VoiceNamePattern.IsMatch(name)
            ? name
            : throw new PiperException(HttpStatusCode.BadRequest, "Stemmens navn skal skrives som hos Piper, fx da_DK-talesyntese-medium.");
    }

    private static PiperException NotInstalled(string voice) =>
        new(HttpStatusCode.NotFound, $"Stemmen {voice} er ikke hentet. Hent den under serverens modeller.");

    /// <summary>Kvaliteten sidst i navnet (x_low, low, medium eller high).</summary>
    private static string Quality(string voice) => voice[(voice.LastIndexOf('-') + 1)..];
}
