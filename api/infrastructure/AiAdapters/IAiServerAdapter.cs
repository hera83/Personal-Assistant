using System.Net;
using api.Infrastructure.AiAdapters.Dtos;

namespace api.Infrastructure.AiAdapters;

/// <summary>
/// Kontrakten for alle AI-server-adaptere (aiservers.md). Forbindelsen gives med ved hvert kald.
/// En adapter, der ikke kan en kapabilitet, kaster AiServerException med 501 (se Capabilities).
/// </summary>
public interface IAiServerAdapter
{
    /// <summary>Servertypen, der gemmes på serveren, fx "Ollama" (AiServerTypes).</summary>
    string ServerType { get; }

    /// <summary>Visningsnavnet i brugerfladen, fx "Ollama" eller "OpenAI-kompatibel".</summary>
    string DisplayName { get; }

    AiServerCapabilities Capabilities { get; }

    /// <summary>Om servertypen har en adresse. En indbygget server (fx Piper i api) har ingen, og adressen gemmes tom.</summary>
    bool RequiresAddress => true;

    /// <summary>
    /// Om modellerne har et kontekstvindue (tokens), som en rolle skal sætte. En model, der kører uden for en sprogmodel (den indbyggede
    /// talegenkendelse), har intet, og så gemmes rollen med 0 og får ingen advarsler om kontekst (step 28).
    /// </summary>
    bool UsesContextWindow => true;

    /// <summary>Find automatisk: svarer adressen som denne servertype? null, hvis ikke.</summary>
    Task<AiServerProbeDto?> ProbeAsync(AiServerConnection connection, CancellationToken cancellationToken = default);

    /// <summary>Serverens version og andre oplysninger. Bruges af Test forbindelse og statusjobbet.</summary>
    Task<AiServerInfoDto> GetInfoAsync(AiServerConnection connection, CancellationToken cancellationToken = default);

    Task<List<AiModelDto>> ListModelsAsync(AiServerConnection connection, CancellationToken cancellationToken = default);

    Task<AiModelDetailsDto> GetModelDetailsAsync(AiServerConnection connection, string model, CancellationToken cancellationToken = default);

    Task<List<AiLoadedModelDto>> ListLoadedModelsAsync(AiServerConnection connection, CancellationToken cancellationToken = default);

    IAsyncEnumerable<AiChatChunkDto> ChatStreamAsync(AiServerConnection connection, AiChatRequestDto request, CancellationToken cancellationToken = default);

    Task<AiEmbeddingResultDto> EmbedAsync(AiServerConnection connection, AiEmbeddingRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>Henter eller opdaterer en model og melder fremdriften. Opdatering er samme kald på et tag, der findes.</summary>
    IAsyncEnumerable<AiModelProgressDto> PullModelAsync(AiServerConnection connection, string model, CancellationToken cancellationToken = default);

    Task DeleteModelAsync(AiServerConnection connection, string model, CancellationToken cancellationToken = default);

    Task UnloadModelAsync(AiServerConnection connection, string model, CancellationToken cancellationToken = default);

    /// <summary>Indlæser modellen i VRAM uden at generere noget (opvarmning, kapabiliteten LoadModel).</summary>
    Task LoadModelAsync(AiServerConnection connection, AiLoadModelRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Tale til tekst (kapabiliteten SpeechToText): én ytring som WAV (16 kHz mono PCM16) bliver til tekst.
    /// Standarden kaster 501, så kun adaptere med tale skal implementere den (aiservers.md regel 2).
    /// </summary>
    Task<AiTranscriptionResultDto> TranscribeAsync(AiServerConnection connection, AiTranscriptionRequestDto request, CancellationToken cancellationToken = default) =>
        throw new AiServerException(HttpStatusCode.NotImplemented, $"{DisplayName} kan ikke lave tale til tekst.");

    /// <summary>
    /// Tekst til tale (kapabiliteten TextToSpeech): én sætning bliver til lyd som PCM16 mono.
    /// Standarden kaster 501, så kun adaptere med tale skal implementere den (aiservers.md regel 2).
    /// </summary>
    Task<AiSpeechResultDto> SynthesizeAsync(AiServerConnection connection, AiSpeechRequestDto request, CancellationToken cancellationToken = default) =>
        throw new AiServerException(HttpStatusCode.NotImplemented, $"{DisplayName} kan ikke lave tekst til tale.");
}
