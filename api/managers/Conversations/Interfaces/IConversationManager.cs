using api.Managers.Conversations.Dtos;

namespace api.Managers.Conversations.Interfaces;

/// <summary>Samtalemotoren: tekst, værktøjer (step 08) og tale (step 12). Svar i møder (step 15) bygges ind her.</summary>
public interface IConversationManager
{
    /// <summary>Assistentens navn, billede og brugerens tema, og om assistenten kan svare (rollen Samtale og serveren bag den).</summary>
    Task<AssistantStatusDto> GetStatusAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Systembeskeden, som en ny samtale ville få med navnet og Soul'en (også før de er gemt) og de værktøjer, brugeren og modellen
    /// til rollen Samtale kan bruge nu. Til Eksempel på prompt under Indstillinger.
    /// </summary>
    Task<string> PreviewSystemPromptAsync(Guid userId, string assistantName, string soul, CancellationToken cancellationToken = default);

    /// <summary>
    /// Indlæser modellen til rollen Samtale og, med Læring og hukommelse, rollen Embeddings, så første svar ikke venter på indlæsningen
    /// (step 44 og 48). Svaret er samtalemodellens. Embeddings venter den højst Conversations:WarmUpWaitSeconds på, og en fejl dér stopper ikke
    /// opvarmningen. Trinene meldes til report, mens de gøres.
    /// </summary>
    Task<WarmUpResultDto> WarmUpAsync(Guid userId, WarmUpReport? report = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Indlæser modellerne til Tale ud (kun med speak, altså når svarene læses op), Tale ind og Samtale, når den håndfri tilstand starter.
    /// En rolle, der fejler, får Failed, og de andre varmes stadig op. Trinene meldes til report.
    /// </summary>
    Task<VoiceWarmUpResultDto> WarmUpVoiceAsync(bool speak = true, WarmUpReport? report = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sender systembeskeden med værktøjerne til rollen Samtale efter opvarmningen, så serveren har begyndelsen af prompten klar til det
    /// første svar (step 24): til en samtale med tekst, en samtale med tale (spoken) eller svar i et møde (meeting). Kaster ikke for en
    /// server, der ikke svarer.
    /// </summary>
    Task PrimeAsync(Guid userId, bool spoken, bool meeting = false, WarmUpReport? report = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Tale ind: én ytring som PCM16 i 16 kHz mono bliver til tekst med rollen Tale ind. Lyden gemmes ikke.
    /// Er teksten et ja eller et nej, står svaret også i ConfirmationAnswer, så en bekræftelse kan besvares med stemmen. Med answer
    /// er ytringen svaret på en bekræftelse, og modellen får at vide, at den hører et kort svar.
    /// Teksten kontrolleres (step 27): ingen ord, tekst på et andet sprog, en tekst der gentager sig og tekstning giver Empty eller
    /// Filtered uden tekst. Med assistantSaid, det assistenten har sagt lige før, er en ytring, der kun gentager det, ekko (Filtered).
    /// </summary>
    Task<TranscriptionResultDto> TranscribeAsync(Guid userId, ReadOnlyMemory<byte> pcm16, bool answer = false, string? assistantSaid = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gemmer brugerens besked, streamer svaret fra rollen Samtale og gemmer det. Uden conversationId startes en ny samtale.
    /// Modellen kan kalde værktøjer (tools.md). Kræver et kald bekræftelse, kaldes confirmAsync, og uden den afvises kaldet.
    /// Vedhæftede filer (højst MaxAttachments) og afsnit fra brugerens dokumenter kommer med i prompten (ConversationManager.Documents.cs).
    /// Med voice.Speak læses svaret op sætning for sætning med rollen Tale ud (AudioStart, Audio og AudioEnd), og med voice.Spoken
    /// gemmes brugerens besked med kilden voice.
    /// Annulleres tokenet, stopper svaret og oplæsningen, og det, der nåede at komme, gemmes med status Cancelled.
    /// </summary>
    /// Med projectId startes en ny samtale i projektet (step 18), og svarene bruger projektets noter og filer først.
    IAsyncEnumerable<ConversationEventDto> SendMessageAsync(Guid userId, Guid? conversationId, string text, IReadOnlyList<Guid>? attachmentIds = null,
        Func<ToolConfirmationDto, CancellationToken, Task<bool>>? confirmAsync = null, VoiceOptionsDto? voice = null, Guid? projectId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Et svar i et møde (step 15), når nogen sagde assistentens navn: kort og med tale ud fra mødet og transskriptionen. Det, deltagerne
    /// siger, er indhold udefra, så handlinger skal godkendes, og kun på skærmen via confirmAsync. Svaret gemmes i transskriptionen ved atMs.
    /// </summary>
    IAsyncEnumerable<ConversationEventDto> AnswerInMeetingAsync(Guid userId, Guid meetingId, string question, long atMs,
        Func<ToolConfirmationDto, CancellationToken, Task<bool>>? confirmAsync = null, CancellationToken cancellationToken = default);
}
