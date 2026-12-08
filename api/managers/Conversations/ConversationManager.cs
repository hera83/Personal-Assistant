using System.Diagnostics;
using System.Text.Json;
using api.Data.Models;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Infrastructure.Connections;
using api.Infrastructure.Realtime;
using api.Managers.Embeddings;
using api.Managers.Conversations.Dtos;
using api.Managers.Conversations.Interfaces;
using api.Repositories.AiServerModels.Interfaces;
using api.Repositories.AiServers.Interfaces;
using api.Repositories.Avatars.Interfaces;
using api.Repositories.Conversations.Interfaces;
using api.Repositories.DocumentChunks.Interfaces;
using api.Repositories.DocumentFiles.Interfaces;
using api.Repositories.DocumentFolders.Interfaces;
using api.Repositories.Meetings.Interfaces;
using api.Repositories.MemoryItems.Interfaces;
using api.Repositories.ModelRoles.Dtos;
using api.Repositories.ModelRoles.Interfaces;
using api.Repositories.Projects.Interfaces;
using api.Repositories.ToolPermissions.Interfaces;
using api.Repositories.TranscriptSegments.Interfaces;
using api.Repositories.UserSettings.Interfaces;
using api.Repositories.SpeechAbbreviations.Interfaces;
using api.Repositories.TaskItems.Interfaces;
using api.Repositories.People.Interfaces;
using api.Tools;
using api.Tools.PeopleReading;

namespace api.Managers.Conversations;

/// <summary>
/// Samtalemotoren (step 07). Bruger altid rollen Samtale og sender rollens kontekstvindue og Hold indlæst med (aiservers.md regel 15).
/// Afsendelse og streaming af svar ligger i ConversationManager.Send.cs og værktøjskaldene i ConversationManager.Tools.cs (tools.md).
/// Assistentens navn og Soul kommer fra brugerens indstillinger og gemmes på samtalen, når den startes (step 10).
/// Hukommelsen og tidligere samtaler kommer med i konteksten før brugerens besked (ConversationManager.Memory.cs, step 13), og svar i møder ligger i
/// ConversationManager.Meetings.cs (step 15). Modelløkken med værktøjer er fælles (ConversationManager.Answer.cs).
/// </summary>
public partial class ConversationManager(
    IConversationRepository conversations,
    IModelRoleRepository modelRoles,
    IAiServerRepository aiServers,
    IAiServerModelRepository aiServerModels,
    IToolPermissionRepository toolPermissions,
    IUserSettingRepository userSettings,
    IAvatarRepository avatars,
    IDocumentChunkRepository documentChunks,
    IDocumentFileRepository documentFiles,
    IDocumentFolderRepository documentFolders,
    IMemoryItemRepository memoryItems,
    IMeetingRepository meetings,
    ITranscriptSegmentRepository transcriptSegments,
    IProjectRepository projects,
    ITaskItemRepository taskItems,
    ISpeechAbbreviationRepository speechAbbreviations,
    IPersonRepository people,
    ToolRegistry tools,
    AiAdapterFactory adapters,
    VoiceActivity voiceActivity,
    PromptPrimeCache primeCache,
    TimeProvider timeProvider,
    IConfiguration configuration,
    ILogger<ConversationManager> logger) : IConversationManager
{
    /// <summary>Den længste besked, brugeren kan sende (tegn).</summary>
    public const int MaxMessageLength = 8000;

    /// <summary>Kontekstvinduet til hukommelsen i Eksempel på prompt, når rollen Samtale mangler.</summary>
    private const int DefaultPreviewContextLength = 8192;

    /// <summary>Overskriften i Eksempel på prompt over det, der står før brugerens besked (step 24).</summary>
    public const string PreviewContextHeading = "--- Før brugerens nyeste besked ---";

    public async Task<AssistantStatusDto> GetStatusAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var settings = await userSettings.GetAsync(userId, cancellationToken);
        var avatar = await avatars.GetAsync(userId, cancellationToken);
        var status = new AssistantStatusDto
        {
            AssistantName = settings.AssistantName,
            AvatarVersion = avatar?.UpdatedAt.Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture),
            Theme = settings.Theme,
            State = AssistantState.NoModel
        };

        // Rollens model og serverens status uden at dekryptere nøglen: statusfeltet skal ikke bruge den.
        var role = (await modelRoles.GetAllAsync(cancellationToken)).FirstOrDefault(x => x.Role == AiModelRoles.Chat);
        var server = role is null ? null : await aiServers.GetByIdAsync(role.AiServerId, cancellationToken);
        if (role is null || server is null)
        {
            return status;
        }

        status.ModelName = role.ModelName;
        status.ServerName = server.Name;
        status.ServerTypeName = adapters.Find(server.ServerType)?.DisplayName ?? server.ServerType;
        status.ServerStatus = server.LastStatus;
        status.ServerStatusMessage = server.LastStatusMessage;
        status.ServerCheckedAt = server.LastCheckedAt;
        status.State = !server.IsActive ? AssistantState.ServerInactive
            : server.LastStatus == ConnectionStatus.Error ? AssistantState.ServerError
            : AssistantState.Ready;
        return status;
    }

    public async Task<string> PreviewSystemPromptAsync(Guid userId, string assistantName, string soul, CancellationToken cancellationToken = default)
    {
        // Som i SendMessageAsync: værktøjerne kommer kun med, når både serveren og modellen til rollen Samtale kan bruge dem.
        // Serveren slås op uden at dekryptere nøglen, fordi eksemplet ikke kalder den.
        var role = (await modelRoles.GetAllAsync(cancellationToken)).FirstOrDefault(x => x.Role == AiModelRoles.Chat);
        var server = role is null ? null : await aiServers.GetByIdAsync(role.AiServerId, cancellationToken);
        var adapter = server is null ? null : adapters.Find(server.ServerType);
        var model = role is null ? null : await aiServerModels.GetByIdAsync(role.AiServerModelId, cancellationToken);
        var settings = await userSettings.GetAsync(userId, cancellationToken);
        var toolNames = adapter is not null && adapter.CapabilitiesFor(server!.DetectedCapabilities).HasFlag(AiServerCapabilities.Tools) &&
                        model?.Capabilities.Contains(AiModelCapabilities.Tools) == true
            ? (await AvailableToolsAsync(userId, settings, cancellationToken)).Select(x => x.Tool.DisplayName).Distinct().ToList()
            : [];
        var prompt = ConversationPromptBuilder.BuildSystemPrompt(assistantName.Trim(), soul.Replace("\r\n", "\n").Trim(), DateTimeOffset.Now, toolNames,
            memory: settings.LearningAndMemory);

        // Det, der står før brugerens besked (step 24): tidspunktet og hukommelsen, som en ny samtale ville få uden et spørgsmål
        // (præferencerne og de nyeste).
        var contextLength = role?.ContextLength ?? DefaultPreviewContextLength;
        var memory = await MemoryContextAsync(userId, null, null, settings, contextLength, null, true, cancellationToken);
        // Personregistret (step 75): uden en besked kun linjen om brugeren.
        var peopleContext = await PeopleContextAsync(userId, null, null, null, settings, contextLength, toolNames.Contains(PeopleReadingTool.Title),
            cancellationToken);
        return $"{prompt}\n\n{PreviewContextHeading}\n\n{ConversationPromptBuilder.BuildMessageContext(DateTimeOffset.Now, [memory, peopleContext])}";
    }

    /// <summary>Så længe venter opvarmningen højst på Embeddings, efter at samtalemodellen er klar (Conversations:WarmUpWaitSeconds).</summary>
    public const int DefaultWarmUpWaitSeconds = 20;

    /// <summary>Så længe efter at systembeskeden er sendt, sendes den ikke igen (Conversations:PrimeReuseSeconds, step 51).</summary>
    public const int DefaultPrimeReuseSeconds = 120;

    /// <summary>
    /// Indlæser rollen Samtale og, når brugeren har Læring og hukommelse, rollen Embeddings på samme tid (step 44 og 48), så første besked ikke
    /// venter på, at embeddingmodellen indlæses. Kun Læring og hukommelse giver hver besked en embedding (ConversationManager.Send). En
    /// dokumentsøgning beder om embeddingen, når en besked henviser til dokumenter, og bruger kun ord, hvis serveren er for langsom, så den
    /// varmes ikke op for den. Svaret er samtalemodellens. Embeddings venter den højst Conversations:WarmUpWaitSeconds (standard 20) på, så en
    /// langsom server ikke holder samtalen tilbage, og en fejl dér stopper aldrig opvarmningen. Trinene meldes til report, mens de gøres.
    /// </summary>
    public async Task<WarmUpResultDto> WarmUpAsync(Guid userId, WarmUpReport? report = null, CancellationToken cancellationToken = default)
    {
        var settings = await userSettings.GetAsync(userId, cancellationToken);
        var embeddings = settings.LearningAndMemory ? WarmUpEmbeddingsAsync(report, cancellationToken) : Task.CompletedTask;
        WarmUpResultDto chat;
        try
        {
            chat = await WarmUpRoleAsync(AiModelRoles.Chat, report, cancellationToken);
        }
        catch
        {
            // Embeddings kaster aldrig (WarmUpEmbeddingsAsync), og samtalemodellens fejl er det, klienten skal have at vide.
            await embeddings;
            throw;
        }

        var seconds = Math.Clamp(configuration.GetValue("Conversations:WarmUpWaitSeconds", DefaultWarmUpWaitSeconds), 0, 120);
        using var wait = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        wait.CancelAfter(TimeSpan.FromSeconds(seconds));
        try
        {
            await embeddings.WaitAsync(wait.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // For langsom: samtalen er klar, og embeddings indlæses videre i baggrunden.
        }

        return chat;
    }

    /// <summary>
    /// Indlæser modellen til rollen Embeddings med en lille embedding (Ollamas indlæsning uden prompt virker ikke for en embeddingmodel), med
    /// rollens kontekstvindue og Hold indlæst. Springes over uden rollen, når serveren er slået fra eller meldt nede, når rollen fjerner modellen
    /// straks (Hold indlæst 0), og mens en tale-samtale eller et møde er i gang (som EmbeddingQuery). Kaster aldrig: en fejl logges som en
    /// advarsel, og søgningen bruger så kun ord, til den virker igen.
    /// </summary>
    private async Task WarmUpEmbeddingsAsync(WarmUpReport? report, CancellationToken cancellationToken)
    {
        string? model = null;
        try
        {
            var selection = await modelRoles.GetSelectionAsync(AiModelRoles.Embeddings, cancellationToken);
            var adapter = EmbeddingQuery.Adapter(selection, adapters);
            if (selection is null || adapter is null || voiceActivity.IsActive || KeepAlive(adapter, selection) == "0")
            {
                return;
            }

            // Er modellen allerede indlæst, er der intet at gøre (step 51).
            if (await IsLoadedAsync(adapter, selection, cancellationToken))
            {
                return;
            }

            model = selection.ModelName;
            await ReportAsync(report, WarmUpSteps.Embeddings, WarmUpStepStates.Loading, model);
            var stopwatch = Stopwatch.StartNew();
            await adapter.EmbedAsync(EmbeddingQuery.Connection(selection), EmbeddingQuery.Request(adapter, selection, ["Hej"]), cancellationToken);
            logger.LogInformation("Model warmed up for the model role {Role} with {Model} in {DurationMs} ms", AiModelRoles.Embeddings,
                selection.ModelName, stopwatch.ElapsedMilliseconds);
            await ReportAsync(report, WarmUpSteps.Embeddings, WarmUpStepStates.Done, model);
        }
        catch (Exception ex) when (ex is AiServerException or ConnectionSecretException)
        {
            logger.LogWarning(ex, "Warming up the model role {Role} failed", AiModelRoles.Embeddings);
            await ReportAsync(report, WarmUpSteps.Embeddings, WarmUpStepStates.Failed, model);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Forbindelsen blev lukket.
        }
    }

    /// <summary>Indlæser rollens model, når serveren kan det (kapabiliteten LoadModel), med rollens kontekstvindue og Hold indlæst.</summary>
    private async Task<WarmUpResultDto> WarmUpRoleAsync(string role, WarmUpReport? report, CancellationToken cancellationToken)
    {
        var selection = await modelRoles.GetSelectionAsync(role, cancellationToken);
        if (selection is null)
        {
            return new WarmUpResultDto { Outcome = WarmUpOutcome.NoModel };
        }

        if (!selection.ServerIsActive)
        {
            return new WarmUpResultDto { Outcome = WarmUpOutcome.ServerInactive, ModelName = selection.ModelName };
        }

        var adapter = adapters.Get(selection.ServerType);
        var keepAlive = KeepAlive(adapter, selection);
        if (!adapter.CapabilitiesFor(selection.ServerCapabilities).HasFlag(AiServerCapabilities.LoadModel) || keepAlive == "0")
        {
            return new WarmUpResultDto { Outcome = WarmUpOutcome.Skipped, ModelName = selection.ModelName };
        }

        // Er modellen allerede indlæst med rollens kontekstvindue, er der intet at gøre, og intet bliver meldt (step 51).
        if (await IsLoadedAsync(adapter, selection, cancellationToken))
        {
            return new WarmUpResultDto { Outcome = WarmUpOutcome.AlreadyLoaded, ModelName = selection.ModelName };
        }

        var step = WarmUpSteps.ForRole(role);
        await ReportAsync(report, step, WarmUpStepStates.Loading, selection.ModelName);
        var stopwatch = Stopwatch.StartNew();
        try
        {
            await adapter.LoadModelAsync(Connection(selection), new AiLoadModelRequestDto
            {
                Model = selection.ModelName,
                ContextLength = ContextLength(adapter, selection),
                KeepAlive = keepAlive
            }, cancellationToken);
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            await ReportAsync(report, step, WarmUpStepStates.Failed, selection.ModelName);
            throw;
        }

        await ReportAsync(report, step, WarmUpStepStates.Done, selection.ModelName);
        return new WarmUpResultDto { Outcome = WarmUpOutcome.Ready, ModelName = selection.ModelName, Seconds = Math.Round(stopwatch.Elapsed.TotalSeconds, 1) };
    }

    /// <summary>Så længe skal en indlæst model mindst blive indlæst, før den regnes som klar. Ellers indlæses den igen, så Hold indlæst bliver fornyet.</summary>
    private static readonly TimeSpan LoadedMargin = TimeSpan.FromMinutes(2);

    /// <summary>
    /// Er rollens model allerede indlæst på serveren med rollens kontekstvindue (step 51)? Serveren spørges (kapabiliteten LoadedModels), og modellen
    /// skal blive indlæst i mindst to minutter endnu. Et andet kontekstvindue betyder, at serveren indlæser modellen igen. Kan serveren ikke
    /// svare, er svaret nej, så modellen indlæses som før.
    /// </summary>
    private async Task<bool> IsLoadedAsync(IAiServerAdapter adapter, ModelRoleSelectionDto selection, CancellationToken cancellationToken)
    {
        if (!adapter.CapabilitiesFor(selection.ServerCapabilities).HasFlag(AiServerCapabilities.LoadedModels))
        {
            return false;
        }

        try
        {
            var loaded = (await adapter.ListLoadedModelsAsync(Connection(selection), cancellationToken))
                .FirstOrDefault(x => string.Equals(x.Name, selection.ModelName, StringComparison.OrdinalIgnoreCase));
            if (loaded is null)
            {
                return false;
            }

            var context = ContextLength(adapter, selection);
            if (context is > 0 && loaded.ContextLength is > 0 && loaded.ContextLength != context)
            {
                return false;
            }

            return loaded.ExpiresAt is null || loaded.ExpiresAt.Value.ToUniversalTime() - timeProvider.GetUtcNow().UtcDateTime > LoadedMargin;
        }
        catch (Exception ex) when (ex is AiServerException or ConnectionSecretException)
        {
            logger.LogDebug(ex, "Could not ask which models are loaded for the model role {Role}", selection.Role);
            return false;
        }
    }

    /// <summary>Melder et trin i opvarmningen til report, når nogen lytter (step 48). step er null for en rolle uden trin.</summary>
    private static Task ReportAsync(WarmUpReport? report, string? step, string state, string? model) =>
        report is null || step is null ? Task.CompletedTask : report(new WarmUpStepDto { Step = step, State = state, Model = model });

    /// <summary>
    /// Sender systembeskeden med værktøjerne til rollen Samtale med et kort testspørgsmål og et svar på ét token, så serveren har
    /// begyndelsen af prompten klar, når brugerens første besked kommer (step 24). Uden det tog det første svar efter opvarmningen 9-10 s
    /// mod 1-1,5 s med `gemma4:e4b-it-qat` og ca. 7.400 tokens på testserveren. Systembeskeden og værktøjerne er de samme som i en ny samtale
    /// (spoken) eller et svar i et møde (meeting). Slået fra med Conversations:PrimeOnWarmUp = false. En server, der ikke svarer, logges som
    /// en advarsel, og intet andet sker. Trinnet Prompt meldes til report, mens systembeskeden sendes (step 48).
    /// </summary>
    public async Task PrimeAsync(Guid userId, bool spoken, bool meeting = false, WarmUpReport? report = null, CancellationToken cancellationToken = default)
    {
        if (!configuration.GetValue("Conversations:PrimeOnWarmUp", true))
        {
            return;
        }

        string? primeModel = null;
        try
        {
            var selection = await modelRoles.GetSelectionAsync(AiModelRoles.Chat, cancellationToken);
            if (selection is null || !selection.ServerIsActive)
            {
                return;
            }

            // Et møde varmer ikke Samtale op, så den ikke skubber Tale ind ud af VRAM (step 15). Kun når de to roller bruger samme model,
            // er den allerede indlæst.
            if (meeting && (await modelRoles.GetSelectionAsync(AiModelRoles.SpeechIn, cancellationToken))?.AiServerModelId != selection.AiServerModelId)
            {
                return;
            }

            var adapter = adapters.Get(selection.ServerType);
            var model = await aiServerModels.GetByIdAsync(selection.AiServerModelId, cancellationToken);
            var settings = await userSettings.GetAsync(userId, cancellationToken);
            var available = adapter.CapabilitiesFor(selection.ServerCapabilities).HasFlag(AiServerCapabilities.Tools) &&
                            model?.Capabilities.Contains(AiModelCapabilities.Tools) == true
                ? await AvailableToolsAsync(userId, settings, cancellationToken)
                : [];
            // De samme funktioner som et svar uden tegn fra beskeden (step 84), så serveren har dem, når den første besked kommer.
            var tools = PlanTools(available, adapter, selection,
                find => meeting
                    ? MeetingSystemPrompt(settings.AssistantName, settings.Soul, available, settings.LearningAndMemory, find)
                    : ConversationPromptBuilder.BuildSystemPrompt(settings.AssistantName, settings.Soul, DateTimeOffset.Now,
                        available.Select(x => x.Tool.DisplayName).Distinct().ToList(), spoken, settings.LearningAndMemory, find),
                "Hej", meeting ? new ToolSelection.Hints(MeetingTaskFunctions, [], string.Empty, string.Empty) : ToolSelection.Hints.None);
            var systemPrompt = tools.SystemPrompt;
            var request = new AiChatRequestDto
            {
                Model = selection.ModelName,
                Messages =
                [
                    new AiChatMessageDto { Role = ConversationRoles.System, Content = systemPrompt },
                    new AiChatMessageDto { Role = ConversationRoles.User, Content = "Hej" }
                ],
                ContextLength = ContextLength(adapter, selection),
                KeepAlive = KeepAlive(adapter, selection),
                Think = model?.Capabilities.Contains(AiModelCapabilities.Thinking) == true ? false : null,
                Tools = tools.Definitions,
                MaxTokens = 1
            };
            // Er den samme systembesked sendt for nylig, har serveren stadig begyndelsen af prompten (step 51).
            var primeKey = PromptPrimeCache.Key(userId, selection.AiServerModelId, request.ContextLength, spoken, meeting, systemPrompt,
                JsonSerializer.Serialize(request.Tools));
            var reuse = TimeSpan.FromSeconds(Math.Clamp(configuration.GetValue("Conversations:PrimeReuseSeconds", DefaultPrimeReuseSeconds), 0, 3600));
            if (primeCache.WasPrimedWithin(primeKey, reuse))
            {
                return;
            }

            primeModel = selection.ModelName;
            await ReportAsync(report, WarmUpSteps.Prompt, WarmUpStepStates.Loading, primeModel);
            var stopwatch = Stopwatch.StartNew();
            await foreach (var _ in adapter.ChatStreamAsync(Connection(selection), request, cancellationToken))
            {
            }

            logger.LogInformation("Prompt primed for the model role {Role} with {Model} in {DurationMs} ms", AiModelRoles.Chat, selection.ModelName,
                stopwatch.ElapsedMilliseconds);
            primeCache.Remember(primeKey);
            await ReportAsync(report, WarmUpSteps.Prompt, WarmUpStepStates.Done, primeModel);
        }
        catch (Exception ex) when (ex is AiServerException or ConnectionSecretException)
        {
            logger.LogWarning(ex, "Priming the prompt of the model role {Role} failed", AiModelRoles.Chat);
            if (primeModel is not null)
            {
                await ReportAsync(report, WarmUpSteps.Prompt, WarmUpStepStates.Failed, primeModel);
            }
        }
    }

    /// <summary>
    /// Beskedens embedding til den hybride søgning i dokumenter, hukommelse og tidligere samtaler (step 25), beregnet én gang pr. svar. Ingen for
    /// talte beskeder, så tale ikke venter på rollen Embeddings, og ingen, når hverken dokumenter eller hukommelse bruges i svaret.
    /// </summary>
    private Task<AiQueryVectorDto?> QueryVectorAsync(string text, bool needed, CancellationToken cancellationToken) =>
        needed ? EmbeddingQuery.CreateAsync(text, modelRoles, adapters, voiceActivity, configuration, logger, cancellationToken) : Task.FromResult<AiQueryVectorDto?>(null);

    private static AiServerConnection Connection(ModelRoleSelectionDto selection) =>
        new(selection.BaseUrl, selection.ApiKey, selection.RequestTimeoutSeconds);

    /// <summary>Rollens kontekstvindue, når serveren kan sætte det pr. kald (kapabiliteten ContextInfo).</summary>
    private static int? ContextLength(IAiServerAdapter adapter, ModelRoleSelectionDto selection) =>
        adapter.CapabilitiesFor(selection.ServerCapabilities).HasFlag(AiServerCapabilities.ContextInfo) ? selection.ContextLength : null;

    /// <summary>Rollens Hold indlæst, når serveren kan holde modellen indlæst (kapabiliteten KeepLoaded).</summary>
    private static string? KeepAlive(IAiServerAdapter adapter, ModelRoleSelectionDto selection) =>
        adapter.CapabilitiesFor(selection.ServerCapabilities).HasFlag(AiServerCapabilities.KeepLoaded) ? selection.KeepAlive : null;
}
