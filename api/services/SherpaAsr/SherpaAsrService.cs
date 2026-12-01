using System.Diagnostics;
using System.Net;
using System.Text.RegularExpressions;
using api.Extensions;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Services.SherpaAsr.Interfaces;
using SherpaOnnx;

namespace api.Services.SherpaAsr;

/// <summary>
/// Den indbyggede talegenkendelse til tale ind (aiservers.md): Whisper, Parakeet og andre modeller fra sherpa-onnx i api's egen proces
/// på processoren, så der intet ekstra er at installere, og modellen ikke skal ligge i VRAM og skiftes ud med samtalemodellen (step 28).
/// Sproget er fast (SherpaAsr:Language, dansk), og lyd uden tale bliver ingen tekst (Silero VAD). Servertypen har ingen adresse
/// (RequiresAddress), modellerne hentes som modeller (PullModelAsync i SherpaAsrService.Download.cs) og ligger i app_files/SpeechModels/.
/// </summary>
public partial class SherpaAsrService(
    SherpaAsrModelStore models,
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration,
    ILogger<SherpaAsrService> logger) : ISherpaAsrService
{
    public const string Family = "sherpa-onnx";

    // Navnet på en udgivelse i sherpa-onnx' asr-models, fx sherpa-onnx-whisper-turbo. Det bliver en del af adressen og mappenavnet.
    private static readonly Regex ModelNamePattern = new(@"^[A-Za-z0-9][A-Za-z0-9._-]{2,100}$", RegexOptions.Compiled);

    public string ServerType => AiServerTypes.SherpaAsr;

    public string DisplayName => "Indbygget talegenkendelse (sherpa-onnx)";

    public bool RequiresAddress => false;

    /// <summary>Modellerne kører på processoren og har intet kontekstvindue.</summary>
    public bool UsesContextWindow => false;

    public AiServerCapabilities Capabilities =>
        AiServerCapabilities.Version | AiServerCapabilities.ListModels | AiServerCapabilities.ModelDetails |
        AiServerCapabilities.LoadedModels | AiServerCapabilities.PullModel | AiServerCapabilities.DeleteModel |
        AiServerCapabilities.UnloadModel | AiServerCapabilities.LoadModel | AiServerCapabilities.SpeechToText;

    /// <summary>Den indbyggede server har ingen adresse, så Find automatisk finder den aldrig.</summary>
    public Task<AiServerProbeDto?> ProbeAsync(AiServerConnection connection, CancellationToken cancellationToken = default) =>
        Task.FromResult<AiServerProbeDto?>(null);

    public Task<AiServerInfoDto> GetInfoAsync(AiServerConnection connection, CancellationToken cancellationToken = default) =>
        Task.FromResult(new AiServerInfoDto
        {
            Version = $"sherpa-onnx {typeof(OfflineRecognizer).Assembly.GetName().Version?.ToString(3)}",
            ModelCount = models.List().Count
        });

    public Task<List<AiModelDto>> ListModelsAsync(AiServerConnection connection, CancellationToken cancellationToken = default) =>
        Task.FromResult(models.List().Select(x => new AiModelDto
        {
            Name = x.Name,
            SizeBytes = x.SizeBytes,
            Family = $"{Family} {x.Kind}",
            Quantization = x.Quantization,
            ModifiedAt = x.UpdatedAt,
            Capabilities = [AiModelCapabilities.Audio]
        }).ToList());

    public Task<AiModelDetailsDto> GetModelDetailsAsync(AiServerConnection connection, string model, CancellationToken cancellationToken = default)
    {
        var name = ValidName(model);
        var installed = models.List().FirstOrDefault(x => x.Name == name) ?? throw NotInstalled(name);
        return Task.FromResult(new AiModelDetailsDto
        {
            Name = name,
            Capabilities = [AiModelCapabilities.Audio],
            Family = $"{Family} {installed.Kind}",
            Quantization = installed.Quantization
        });
    }

    /// <summary>Modellerne i hukommelsen. De ligger i RAM og ikke i VRAM, så SizeVramBytes ikke er sat.</summary>
    public Task<List<AiLoadedModelDto>> ListLoadedModelsAsync(AiServerConnection connection, CancellationToken cancellationToken = default) =>
        Task.FromResult(models.LoadedModels.Select(x => new AiLoadedModelDto { Name = x.Name, SizeBytes = x.SizeBytes }).ToList());

    public IAsyncEnumerable<AiChatChunkDto> ChatStreamAsync(AiServerConnection connection, AiChatRequestDto request, CancellationToken cancellationToken = default) =>
        throw new SherpaAsrException(HttpStatusCode.NotImplemented, "Den indbyggede talegenkendelse kan kun skrive tale ned. Vælg en anden server til samtale.");

    public Task<AiEmbeddingResultDto> EmbedAsync(AiServerConnection connection, AiEmbeddingRequestDto request, CancellationToken cancellationToken = default) =>
        throw new SherpaAsrException(HttpStatusCode.NotImplemented, "Den indbyggede talegenkendelse kan ikke lave embeddings.");

    public async Task DeleteModelAsync(AiServerConnection connection, string model, CancellationToken cancellationToken = default)
    {
        var name = ValidName(model);
        if (!await models.DeleteAsync(name))
        {
            throw NotInstalled(name);
        }

        logger.LogInformation("Speech recognition model {Model} deleted", name);
    }

    public async Task UnloadModelAsync(AiServerConnection connection, string model, CancellationToken cancellationToken = default) =>
        await models.UnloadAsync(ValidName(model));

    /// <summary>Opvarmning: indlæser modellen og afkoder et sekund stilhed, for den første afkodning er langsommere end de næste (4,5 s mod 3,5 s i spiket).</summary>
    public async Task LoadModelAsync(AiServerConnection connection, AiLoadModelRequestDto request, CancellationToken cancellationToken = default)
    {
        var (model, loadedNow) = await models.GetAsync(ValidName(request.Model), cancellationToken);
        if (loadedNow)
        {
            await model.TranscribeAsync(new float[SherpaAsrVad.SampleRate], cancellationToken);
        }
    }

    /// <summary>
    /// Skriver én ytring ned: VAD'en finder stykkerne med tale (ingen tale giver tom tekst), og hvert stykke afkodes for sig og sættes sammen.
    /// Sproget og instruktionerne i kaldet bruges ikke: sproget er fast, og modellen får ingen instruktion (den er ikke en samtalemodel).
    /// </summary>
    public async Task<AiTranscriptionResultDto> TranscribeAsync(AiServerConnection connection, AiTranscriptionRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var name = ValidName(request.Model);
        float[] samples;
        try
        {
            var (pcm, sampleRate) = PcmAudioHelper.ReadWav(request.Wav);
            samples = PcmAudioHelper.ToFloat(sampleRate == SherpaAsrVad.SampleRate ? pcm : PcmAudioHelper.Resample(pcm, sampleRate, SherpaAsrVad.SampleRate));
        }
        catch (InvalidDataException ex)
        {
            throw new SherpaAsrException(HttpStatusCode.BadRequest, ex.Message);
        }

        var (model, loadedNow) = await models.GetAsync(name, cancellationToken);
        var vad = models.GetVad();
        var chunks = vad is null ? SherpaAsrVad.Fixed(samples) : vad.Chunks(samples);
        var stopwatch = Stopwatch.StartNew();
        var parts = new List<string>();
        foreach (var chunk in chunks)
        {
            if (SherpaAsrText.Clean(await model.TranscribeAsync(chunk, cancellationToken)) is { Length: > 0 } text)
            {
                parts.Add(text);
            }
        }

        logger.LogDebug("Speech recognition {Model}: {Chunks} chunks of speech, decoded in {Ms} ms (VAD {Vad})", name, chunks.Count, stopwatch.ElapsedMilliseconds,
            vad is null ? "off" : "on");
        return new AiTranscriptionResultDto
        {
            Text = string.Join(' ', parts),
            LoadSeconds = loadedNow ? model.LoadSeconds : 0
        };
    }

    /// <summary>Navnet uden mellemrum, når det passer til en udgivelse i sherpa-onnx' asr-models. Ellers 400.</summary>
    public static string ValidName(string model)
    {
        var name = model.Trim();
        return ModelNamePattern.IsMatch(name) && !name.Contains("..", StringComparison.Ordinal)
            ? name
            : throw new SherpaAsrException(HttpStatusCode.BadRequest, "Modellens navn skal være som i sherpa-onnx' udgivelse asr-models, fx sherpa-onnx-whisper-turbo.");
    }

    private static SherpaAsrException NotInstalled(string model) =>
        new(HttpStatusCode.NotFound, $"Modellen {model} er ikke hentet. Hent den under serverens modeller.");
}
