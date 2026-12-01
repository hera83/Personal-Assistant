using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using api.Extensions;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Infrastructure.Connections;
using api.Managers.AiServers.Dtos;
using api.Repositories.AiServerModels.Dtos;
using api.Repositories.AiServers.Dtos;
using api.Repositories.ModelRoles.Dtos;

namespace api.Managers.AiServers;

/// <summary>GPU-profiler, modelroller, VRAM-budgettet pr. server og Test modeller (step 06).</summary>
public partial class AiServerManager
{
    private static readonly JsonSerializerOptions KvLayoutJsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>Hold indlæst i Ollamas format: -1 (altid), 0 (fjern straks) eller fx 30m og 2h.</summary>
    private static readonly Regex KeepAlivePattern = new(@"^(-1|0|\d{1,4}[smh])$", RegexOptions.Compiled);

    private const int MaxGpus = 16;
    private const int MinRoleContextLength = 512;

    private static readonly Dictionary<string, string> CapabilityLabels = new()
    {
        [AiModelCapabilities.Completion] = "Tekst",
        [AiModelCapabilities.Tools] = "Værktøjer",
        [AiModelCapabilities.Embedding] = "Embeddings",
        [AiModelCapabilities.Audio] = "Lyd",
        [AiModelCapabilities.Speech] = "Tale"
    };

    /// <summary>Det, serveren skal kunne for roller med RequiredServerCapability (tale ind og tale ud).</summary>
    private static readonly Dictionary<AiServerCapabilities, string> ServerCapabilityLabels = new()
    {
        [AiServerCapabilities.SpeechToText] = "lave tale til tekst",
        [AiServerCapabilities.TextToSpeech] = "læse tekst op"
    };

    public Task<GpuProfileDto?> GetGpuProfileAsync(Guid serverId, CancellationToken cancellationToken = default) =>
        aiServers.GetGpuProfileAsync(serverId, cancellationToken);

    public async Task<(UpdateGpuProfileOutcome Outcome, GpuProfileDto? Profile)> UpdateGpuProfileAsync(Guid serverId, UpdateGpuProfileDto dto,
        CancellationToken cancellationToken = default)
    {
        if (!VramCalculator.KvCacheTypes.Contains(dto.KvCacheType))
        {
            return (UpdateGpuProfileOutcome.InvalidKvCacheType, null);
        }

        var profile = await aiServers.UpdateGpuProfileAsync(serverId, new UpdateGpuProfileDto
        {
            Gpus = dto.Gpus.Take(MaxGpus).ToList(),
            ReservedVramBytes = dto.ReservedVramBytes,
            KvCacheType = dto.KvCacheType,
            ParallelRequests = dto.ParallelRequests,
            SafetyMarginPercent = dto.SafetyMarginPercent
        }, cancellationToken);
        return profile is null ? (UpdateGpuProfileOutcome.NotFound, null) : (UpdateGpuProfileOutcome.Success, profile);
    }

    public async Task<RolesOverviewDto> GetRolesOverviewAsync(CancellationToken cancellationToken = default)
    {
        var data = await LoadRoleDataAsync(cancellationToken);
        var assignments = (await modelRoles.GetAllAsync(cancellationToken))
            .Select(x => new SetModelRoleDto { Role = x.Role, AiServerModelId = x.AiServerModelId, ContextLength = x.ContextLength, KeepAlive = x.KeepAlive })
            .ToList();
        return BuildOverview(assignments, data);
    }

    public async Task<SaveRolesResultDto> SaveRolesAsync(List<SetModelRoleDto> roles, CancellationToken cancellationToken = default)
    {
        var data = await LoadRoleDataAsync(cancellationToken);
        var errors = new Dictionary<string, List<string>>();
        void Error(string role, string message)
        {
            if (!errors.TryGetValue(role, out var list))
            {
                errors[role] = list = [];
            }

            list.Add(message);
        }

        var valid = new List<SetModelRoleDto>();
        foreach (var role in roles)
        {
            var info = AiModelRoles.Find(role.Role);
            if (info is null || valid.Any(x => x.Role == role.Role))
            {
                Error(role.Role, "Ukendt eller gentaget rolle.");
                continue;
            }

            if (!data.Models.TryGetValue(role.AiServerModelId, out var model))
            {
                Error(role.Role, "Modellen findes ikke, eller den er ikke aktiveret.");
                continue;
            }

            if (!model.Capabilities.Contains(info.RequiredCapability))
            {
                Error(role.Role, $"{info.DisplayName} kræver en model med evnen {CapabilityLabels.GetValueOrDefault(info.RequiredCapability, info.RequiredCapability)}.");
            }

            // Tale ind og tale ud kræver også, at serveren kan det (aiservers.md regel 21).
            if (info.RequiredServerCapability != AiServerCapabilities.None)
            {
                var server = data.Servers.GetValueOrDefault(model.AiServerId);
                var serverCapabilities = server is null ? AiServerCapabilities.None
                    : adapters.Find(server.ServerType)?.CapabilitiesFor(server.DetectedCapabilities) ?? AiServerCapabilities.None;
                if (!serverCapabilities.HasFlag(info.RequiredServerCapability))
                {
                    Error(role.Role, $"{info.DisplayName} kræver en server, der kan {ServerCapabilityLabels.GetValueOrDefault(info.RequiredServerCapability, info.RequiredServerCapability.ToString())}.");
                }
            }

            // Roller uden kontekstvindue (Tale ud) og modeller uden (den indbyggede talegenkendelse, step 28) gemmes med 0.
            var usesContext = info.UsesContextWindow && UsesContextWindow(data, model);
            var contextLength = usesContext ? role.ContextLength : 0;
            if (usesContext && role.ContextLength < MinRoleContextLength)
            {
                Error(role.Role, $"Kontekstvinduet skal være mindst {MinRoleContextLength} tokens.");
            }
            else if (usesContext && model.ContextLength is { } max && role.ContextLength > max)
            {
                Error(role.Role, $"Kontekstvinduet er større end modellens maksimum på {max} tokens.");
            }

            var keepAlive = string.IsNullOrWhiteSpace(role.KeepAlive) ? null : role.KeepAlive.Trim();
            if (keepAlive is not null && !KeepAlivePattern.IsMatch(keepAlive))
            {
                Error(role.Role, "Hold indlæst skal være fx 30m, 2h, -1 (altid) eller 0.");
            }

            valid.Add(new SetModelRoleDto { Role = role.Role, AiServerModelId = role.AiServerModelId, ContextLength = contextLength, KeepAlive = keepAlive });
        }

        // VRAM-budgettet: rollernes modeller skal kunne ligge i VRAM samtidig på hver server, der har en GPU-profil. En rolle, der må
        // skiftes ud (Tale ind), skal kun kunne ligge der alene (BuildRoleStatus).
        if (errors.Count == 0)
        {
            foreach (var status in BuildOverview(valid, data).Roles.Where(x => x.Fits == false && x.AiServerModelId is not null))
            {
                var alone = AiModelRoles.Find(status.Role)?.CanSwapInVram == true;
                Error(status.Role, (status.MaxContextLength is > 0, alone) switch
                {
                    (true, false) => $"Passer ikke i VRAM på {status.ServerName}: højst {status.MaxContextLength} tokens med de andre roller på serveren.",
                    (false, false) => $"Passer ikke i VRAM på {status.ServerName}, heller ikke med det mindste kontekstvindue, sammen med de andre roller.",
                    (true, true) => $"Passer ikke i VRAM på {status.ServerName}, heller ikke alene: højst {status.MaxContextLength} tokens.",
                    (false, true) => $"Passer ikke i VRAM på {status.ServerName}, heller ikke alene med det mindste kontekstvindue."
                });
            }
        }

        if (errors.Count > 0)
        {
            return new SaveRolesResultDto { Outcome = SaveRolesOutcome.Invalid, Errors = errors };
        }

        await modelRoles.SaveAllAsync(valid, cancellationToken);
        return new SaveRolesResultDto { Outcome = SaveRolesOutcome.Success, Overview = await GetRolesOverviewAsync(cancellationToken) };
    }

    public async Task<List<RoleTestResultDto>> TestRolesAsync(string? role = null, CancellationToken cancellationToken = default)
    {
        var overview = await GetRolesOverviewAsync(cancellationToken);
        var results = new List<RoleTestResultDto>();
        foreach (var status in overview.Roles.Where(x => x.AiServerModelId is not null && (role is null || x.Role == role)))
        {
            var result = new RoleTestResultDto { Role = status.Role, DisplayName = status.DisplayName, ModelName = status.ModelName ?? string.Empty };
            results.Add(result);
            result.EstimatedVramBytes = overview.Budgets.FirstOrDefault(x => x.AiServerId == status.AiServerId)?.Items
                .FirstOrDefault(x => x.AiServerModelId == status.AiServerModelId)?.TotalBytes;
            var stopwatch = Stopwatch.StartNew();

            // Test modeller er en test ligesom Test forbindelse: en model, der ikke svarer, er et forventet udfald,
            // som vises for rollen, så de andre roller stadig testes (aiservers.md regel 18 og connections.md regel 9).
            try
            {
                await TestRoleAsync(status, result, cancellationToken);
            }
            catch (AiServerException ex)
            {
                result.Error = ex.Message;
            }
            catch (ConnectionSecretException ex)
            {
                result.Error = ex.Message;
            }

            result.Seconds = Math.Round(stopwatch.Elapsed.TotalSeconds, 2);
        }

        return results;
    }

    private async Task TestRoleAsync(RoleStatusDto status, RoleTestResultDto result, CancellationToken cancellationToken)
    {
        var selection = await modelRoles.GetSelectionAsync(status.Role, cancellationToken);
        if (selection is null)
        {
            result.Error = "Rollen er ikke sat.";
            return;
        }

        if (!selection.ServerIsActive)
        {
            result.Error = "Serveren er slået fra.";
            return;
        }

        var adapter = adapters.Get(selection.ServerType);
        var capabilities = adapter.CapabilitiesFor(selection.ServerCapabilities);
        var connection = new AiServerConnection(selection.BaseUrl, selection.ApiKey, selection.RequestTimeoutSeconds);
        var canSetContext = capabilities.HasFlag(AiServerCapabilities.ContextInfo);

        // Modellen skal blive indlæst, til VRAM er målt, også når rollen fjerner den straks.
        var keepAlive = !capabilities.HasFlag(AiServerCapabilities.KeepLoaded) ? null
            : selection.KeepAlive is null or "0" ? "1m" : selection.KeepAlive;

        if (status.Role == AiModelRoles.SpeechOut)
        {
            var speech = await adapter.SynthesizeAsync(connection, new AiSpeechRequestDto { Model = selection.ModelName, Text = AiSpeech.TestSentence }, cancellationToken);
            if (speech.Pcm16.Length == 0)
            {
                result.Error = "Stemmen gav ingen lyd.";
                return;
            }
        }
        else if (status.Role is AiModelRoles.SpeechIn or AiModelRoles.Transcription)
        {
            if (!await TestSpeechInAsync(adapter, connection, selection, canSetContext, keepAlive, result, cancellationToken))
            {
                return;
            }
        }
        else if (status.Role == AiModelRoles.Embeddings)
        {
            await adapter.EmbedAsync(connection, new AiEmbeddingRequestDto
            {
                Model = selection.ModelName,
                Inputs = ["Test af modelrollen."],
                KeepAlive = keepAlive,
                ContextLength = canSetContext ? selection.ContextLength : null
            }, cancellationToken);
        }
        else
        {
            var thinking = (await aiServerModels.GetByIdAsync(selection.AiServerModelId, cancellationToken))?.Capabilities.Contains(AiModelCapabilities.Thinking) == true;
            AiChatChunkDto? last = null;
            await foreach (var chunk in adapter.ChatStreamAsync(connection, new AiChatRequestDto
            {
                Model = selection.ModelName,
                Messages = [new AiChatMessageDto { Role = "user", Content = "Svar kun med ordet OK." }],
                Temperature = 0,
                MaxTokens = 32,
                ContextLength = canSetContext ? selection.ContextLength : null,
                KeepAlive = keepAlive,
                Think = thinking ? false : null
            }, cancellationToken))
            {
                if (chunk.Done)
                {
                    last = chunk;
                }
            }

            result.LoadSeconds = last?.LoadSeconds is { } load ? Math.Round(load, 2) : null;
            result.TokensPerSecond = last is { CompletionTokens: > 0, EvalSeconds: > 0 } ? Math.Round(last.CompletionTokens.Value / last.EvalSeconds.Value, 1) : null;

            // Samtalen bruger værktøjer (tools.md): kan modellen kalde et pålideligt?
            var model = await aiServerModels.GetByIdAsync(selection.AiServerModelId, cancellationToken);
            if (status.Role == AiModelRoles.Chat && capabilities.HasFlag(AiServerCapabilities.Tools) &&
                model?.Capabilities.Contains(AiModelCapabilities.Tools) == true)
            {
                await TestToolCallAsync(adapter, connection, selection, canSetContext, keepAlive, thinking, result, cancellationToken);
            }
        }

        result.Ok = true;

        // Kalibrering: det faktiske forbrug og kontekstvindue, når serveren oplyser dem.
        if (capabilities.HasFlag(AiServerCapabilities.LoadedModels))
        {
            var loaded = (await adapter.ListLoadedModelsAsync(connection, cancellationToken)).FirstOrDefault(x => x.Name == selection.ModelName);
            if (loaded is { SizeBytes: > 0, ContextLength: > 0 })
            {
                result.ContextLength = loaded.ContextLength;
                result.MeasuredVramBytes = loaded.SizeBytes;
                result.FullyInVram = loaded.SizeVramBytes is null ? null : loaded.SizeVramBytes >= loaded.SizeBytes;
                await aiServerModels.SaveMeasurementAsync(selection.AiServerModelId, loaded.SizeBytes.Value, loaded.ContextLength.Value, cancellationToken);
            }
        }
    }

    /// <summary>
    /// Tale ind testes med testsætningen læst op af rollen Tale ud, så testen ikke kræver en lydfil. Lyden omsamples til 16 kHz
    /// som fra browseren. false, når testen ikke kunne køres eller ikke hørte noget (fejlen står i result).
    /// </summary>
    private async Task<bool> TestSpeechInAsync(IAiServerAdapter adapter, AiServerConnection connection, ModelRoleSelectionDto selection, bool canSetContext,
        string? keepAlive, RoleTestResultDto result, CancellationToken cancellationToken)
    {
        var speechOut = await modelRoles.GetSelectionAsync(AiModelRoles.SpeechOut, cancellationToken);
        if (speechOut is null || !speechOut.ServerIsActive)
        {
            result.Error = "Tale ind testes med en sætning fra Tale ud. Sæt rollen Tale ud, og test igen.";
            return false;
        }

        var spoken = await adapters.Get(speechOut.ServerType).SynthesizeAsync(
            new AiServerConnection(speechOut.BaseUrl, speechOut.ApiKey, speechOut.RequestTimeoutSeconds),
            new AiSpeechRequestDto { Model = speechOut.ModelName, Text = AiSpeech.TestSentence }, cancellationToken);
        var wav = PcmAudioHelper.ToWav(PcmAudioHelper.Resample(spoken.Pcm16, spoken.SampleRate, PcmAudioHelper.SpeechInSampleRate),
            PcmAudioHelper.SpeechInSampleRate);
        var thinking = (await aiServerModels.GetByIdAsync(selection.AiServerModelId, cancellationToken))?.Capabilities.Contains(AiModelCapabilities.Thinking) == true;
        var transcript = await adapter.TranscribeAsync(connection, new AiTranscriptionRequestDto
        {
            Model = selection.ModelName,
            Wav = wav,
            Language = AiSpeech.Language,
            Instructions = AiSpeech.DanishTranscriptionInstructions,
            ContextLength = canSetContext ? selection.ContextLength : null,
            KeepAlive = keepAlive,
            Think = thinking ? false : null
        }, cancellationToken);

        result.LoadSeconds = transcript.LoadSeconds is { } load ? Math.Round(load, 2) : null;
        result.Transcript = transcript.Text;
        if (transcript.Text.Length == 0)
        {
            result.Error = "Modellen hørte ingenting i testsætningen.";
            return false;
        }

        return true;
    }

    /// <summary>Testværktøjet til Test modeller. Det køres aldrig: testen ser kun, om modellen kalder det.</summary>
    private const string TestToolName = "get_test_number";

    /// <summary>
    /// Plads til, at modellen tænker, før den kalder værktøjet. Nogle servere kan ikke slå tænkning fra (fx Ollamas /v1), og med 64 tokens
    /// nåede Gemma 4 ikke frem til kaldet (målt i step 09). Kaldet afslutter svaret, så modeller, der ikke tænker, bruger kun få tokens.
    /// </summary>
    private const int TestToolMaxTokens = 1024;

    /// <summary>
    /// Beder modellen kalde et testværktøj. Som resten af Test modeller er en server, der ikke kan værktøjer, et forventet udfald,
    /// som vises for rollen (aiservers.md regel 18).
    /// </summary>
    private static async Task TestToolCallAsync(IAiServerAdapter adapter, AiServerConnection connection, ModelRoleSelectionDto selection, bool canSetContext,
        string? keepAlive, bool thinking, RoleTestResultDto result, CancellationToken cancellationToken)
    {
        try
        {
            var called = false;
            await foreach (var chunk in adapter.ChatStreamAsync(connection, new AiChatRequestDto
            {
                Model = selection.ModelName,
                Messages = [new AiChatMessageDto { Role = "user", Content = $"Kald værktøjet {TestToolName}, og svar med tallet." }],
                Temperature = 0,
                MaxTokens = TestToolMaxTokens,
                ContextLength = canSetContext ? selection.ContextLength : null,
                KeepAlive = keepAlive,
                Think = thinking ? false : null,
                Tools =
                [
                    new AiToolDefinitionDto
                    {
                        Name = TestToolName,
                        Description = "Returns the test number.",
                        ParametersSchema = JsonDocument.Parse("{\"type\":\"object\",\"properties\":{}}").RootElement.Clone()
                    }
                ]
            }, cancellationToken))
            {
                called |= chunk.ToolCalls?.Any(x => x.Name == TestToolName) == true;
            }

            result.ToolsOk = called;
        }
        catch (AiServerException ex)
        {
            result.ToolsOk = false;
            result.ToolsError = ex.Message;
        }
    }

    /// <summary>Alt, rollerne og budgettet bygger på: aktiverede modeller, servere og GPU-profiler.</summary>
    private async Task<RoleData> LoadRoleDataAsync(CancellationToken cancellationToken) => new(
        (await aiServerModels.GetAllAsync(cancellationToken)).ToDictionary(x => x.Id),
        (await aiServers.GetAllAsync(cancellationToken)).ToDictionary(x => x.Id),
        (await aiServers.GetGpuProfilesAsync(cancellationToken)).ToDictionary(x => x.AiServerId));

    private sealed record RoleData(Dictionary<Guid, AiServerModelDto> Models, Dictionary<Guid, AiServerDto> Servers, Dictionary<Guid, GpuProfileDto> Profiles);

    private RolesOverviewDto BuildOverview(List<SetModelRoleDto> assignments, RoleData data)
    {
        var assigned = assignments.Where(x => data.Models.ContainsKey(x.AiServerModelId)).ToList();
        var budgets = new List<ServerBudgetDto>();
        foreach (var serverId in assigned.Select(x => data.Models[x.AiServerModelId].AiServerId)
                     .Concat(data.Profiles.Values.Where(x => x.Gpus.Count > 0).Select(x => x.AiServerId)).Distinct())
        {
            if (data.Servers.TryGetValue(serverId, out var server) && data.Profiles.TryGetValue(serverId, out var profile))
            {
                budgets.Add(BuildBudget(server, profile, assigned.Where(x => data.Models[x.AiServerModelId].AiServerId == serverId).ToList(), data));
            }
        }

        return new RolesOverviewDto
        {
            Roles = AiModelRoles.All.Select(role => BuildRoleStatus(role, assigned, data, budgets)).ToList(),
            Models = data.Models.Values
                .Where(x => data.Servers.ContainsKey(x.AiServerId))
                .OrderBy(x => data.Servers[x.AiServerId].Name).ThenBy(x => x.Name)
                .Select(x =>
                {
                    var server = data.Servers[x.AiServerId];
                    var capabilities = adapters.Find(server.ServerType)?.CapabilitiesFor(server.DetectedCapabilities) ?? AiServerCapabilities.None;
                    return new RoleModelOptionDto
                    {
                        Id = x.Id,
                        Name = x.Name,
                        AiServerId = x.AiServerId,
                        ServerName = server.Name,
                        Capabilities = x.Capabilities,
                        ContextLength = x.ContextLength,
                        FixedContext = !capabilities.HasFlag(AiServerCapabilities.ContextInfo),
                        CanKeepLoaded = capabilities.HasFlag(AiServerCapabilities.KeepLoaded)
                    };
                })
                .ToList(),
            Budgets = budgets.OrderBy(x => x.ServerName).ToList()
        };
    }

    private static ServerBudgetDto BuildBudget(AiServerDto server, GpuProfileDto profile, List<SetModelRoleDto> roles, RoleData data)
    {
        var settings = Settings(profile);
        var total = profile.Gpus.Sum(x => x.VramBytes);
        var budget = new ServerBudgetDto
        {
            AiServerId = server.Id,
            ServerName = server.Name,
            HasGpuProfile = profile.Gpus.Count > 0,
            GpuSummary = string.Join(" + ", profile.Gpus.Select(x => x.Name)),
            TotalVramBytes = total,
            ReservedVramBytes = profile.ReservedVramBytes,
            SafetyMarginPercent = profile.SafetyMarginPercent,
            UsableBytes = VramCalculator.UsableBytes(total, profile.ReservedVramBytes, profile.SafetyMarginPercent)
        };

        // Roller, der deler en model, deler den indlæste model: den største kontekst tæller.
        foreach (var group in roles.GroupBy(x => x.AiServerModelId))
        {
            var model = data.Models[group.Key];
            var context = group.Max(x => x.ContextLength);
            var input = Input(model);
            var estimate = VramCalculator.Estimate(input, context, settings);
            budget.Items.Add(new BudgetItemDto
            {
                AiServerModelId = model.Id,
                ModelName = model.Name,
                Roles = group.Select(x => AiModelRoles.Find(x.Role)?.DisplayName ?? x.Role).ToList(),
                // Deler en rolle, der ikke må skiftes ud, modellen, ligger den fast i VRAM.
                Swappable = group.All(x => AiModelRoles.Find(x.Role)?.CanSwapInVram == true),
                ContextLength = context,
                Source = estimate.Source,
                BaseBytes = estimate.BaseBytes,
                KvBytes = estimate.KvBytes,
                TotalBytes = estimate.TotalBytes,
                MeasuredVramBytes = model.MeasuredVramBytes,
                MeasuredContextLength = model.MeasuredContextLength,
                EstimatedAtMeasuredBytes = model.MeasuredContextLength is { } measuredContext
                    ? VramCalculator.Estimate(new ModelVramInputDto
                    {
                        SizeBytes = input.SizeBytes,
                        ManualVramBytes = input.ManualVramBytes,
                        ManualKvBytesPerToken = input.ManualKvBytesPerToken,
                        KvLayout = input.KvLayout
                    }, measuredContext, settings).TotalBytes
                    : null
            });
        }

        budget.UsedBytes = budget.Items.Sum(x => x.TotalBytes ?? 0);
        budget.ResidentBytes = budget.Items.Where(x => !x.Swappable).Sum(x => x.TotalBytes ?? 0);
        budget.Incomplete = budget.Items.Any(x => x.TotalBytes is null);
        budget.Fits = budget.UsedBytes <= budget.UsableBytes;
        budget.SwapRequired = !budget.Fits && budget.ResidentBytes <= budget.UsableBytes &&
                              budget.Items.Where(x => x.Swappable).All(x => (x.TotalBytes ?? 0) <= budget.UsableBytes);
        return budget;
    }

    /// <summary>Har modellens server et kontekstvindue, som rollen skal sætte? Ikke den indbyggede talegenkendelse, der kører på processoren.</summary>
    private bool UsesContextWindow(RoleData data, AiServerModelDto model) =>
        !data.Servers.TryGetValue(model.AiServerId, out var server) || (adapters.Find(server.ServerType)?.UsesContextWindow ?? true);

    private RoleStatusDto BuildRoleStatus(AiModelRole role, List<SetModelRoleDto> assigned, RoleData data, List<ServerBudgetDto> budgets)
    {
        var status = new RoleStatusDto
        {
            Role = role.Role,
            DisplayName = role.DisplayName,
            Description = role.Description,
            RequiredCapability = role.RequiredCapability,
            UsesContextWindow = role.UsesContextWindow
        };

        var assignment = assigned.FirstOrDefault(x => x.Role == role.Role);
        if (assignment is null)
        {
            return status;
        }

        var model = data.Models[assignment.AiServerModelId];
        var server = data.Servers.GetValueOrDefault(model.AiServerId);
        var capabilities = server is null ? AiServerCapabilities.None
            : adapters.Find(server.ServerType)?.CapabilitiesFor(server.DetectedCapabilities) ?? AiServerCapabilities.None;
        status.AiServerModelId = model.Id;
        status.ModelName = model.Name;
        status.AiServerId = model.AiServerId;
        status.ServerName = server?.Name;
        status.ContextLength = assignment.ContextLength;
        status.KeepAlive = assignment.KeepAlive;
        status.ModelMaxContextLength = model.ContextLength;
        status.FixedContext = !capabilities.HasFlag(AiServerCapabilities.ContextInfo);
        status.UsesContextWindow = role.UsesContextWindow && UsesContextWindow(data, model);

        if (server is { IsActive: false })
        {
            status.Warnings.Add("Serveren er slået fra, så rollen kan ikke bruges.");
        }

        if (role.Role == AiModelRoles.Chat && !model.Capabilities.Contains(AiModelCapabilities.Tools))
        {
            status.Warnings.Add("Modellen kan ikke bruge værktøjer, så assistenten kan ikke slå op eller regne med den.");
        }

        // Tale ind og Samtale bruges efter hinanden i hver ytring. Er det to modeller på samme server, skal serveren have begge indlæst
        // eller skifte imellem dem. På V100-testserveren tog tale ind så 6-8 s mod under 1 s med én model (efter step 12).
        var chat = assigned.FirstOrDefault(x => x.Role == AiModelRoles.Chat);
        if (role.Role == AiModelRoles.SpeechIn && chat is not null && chat.AiServerModelId != model.Id &&
            data.Models.TryGetValue(chat.AiServerModelId, out var chatModel) && chatModel.AiServerId == model.AiServerId)
        {
            status.Warnings.Add($"Samtale bruger en anden model ({chatModel.Name}) på samme server. Når du taler, skal serveren så have begge " +
                                "modeller indlæst eller skifte imellem dem, og det gør tale langsom. Vælg samme model til Samtale og Tale ind, " +
                                "fx en model, der både kan lyd og samtale, og samme kontekstvindue.");
        }

        var sharing = assigned.Where(x => x.AiServerModelId == model.Id && x.Role != role.Role && x.ContextLength != assignment.ContextLength).ToList();
        if (sharing.Count > 0)
        {
            status.Warnings.Add($"Samme model som {string.Join(" og ", sharing.Select(x => AiModelRoles.Find(x.Role)?.DisplayName))} med et andet kontekstvindue. " +
                                "Serveren indlæser modellen igen ved hvert skift, så brug samme kontekstvindue.");
        }

        var budget = budgets.FirstOrDefault(x => x.AiServerId == model.AiServerId);
        var item = budget?.Items.FirstOrDefault(x => x.AiServerModelId == model.Id);
        if (budget is null || !budget.HasGpuProfile || item is null)
        {
            // En rolle uden kontekstvindue (Tale ud med Piper, Tale ind med den indbyggede talegenkendelse, der kører på processoren) har intet at beregne.
            if (status.UsesContextWindow)
            {
                status.Warnings.Add("Skriv serverens GPU'er ind under fanen GPU på serveren for at beregne VRAM og kontekstvindue.");
            }

            return status;
        }

        switch (item.Source)
        {
            case VramSource.Unknown:
                status.Warnings.Add("Modellens VRAM kan ikke beregnes. Skriv VRAM-forbruget under modellens evner, eller kør Test modeller.");
                return status;
            case VramSource.Estimated:
                status.Warnings.Add("VRAM er et estimat ud fra modellens filstørrelse. Kør Test modeller for at måle det.");
                break;
        }

        if (item.KvBytes is null)
        {
            status.Warnings.Add("Modellens KV-cache er ukendt, så kontekstvinduet er ikke regnet med. Skriv KV pr. token under modellens evner.");
        }

        var settings = Settings(data.Profiles[model.AiServerId]);
        if (item.Swappable)
        {
            // Tale ind skal kun kunne ligge i VRAM alene. Kan den ikke være der sammen med de andre, skifter serveren modellerne ud.
            status.MaxContextLength = VramCalculator.MaxContextLength(Input(model), budget.UsableBytes, 0, model.ContextLength, settings);
            status.Fits = (item.TotalBytes ?? 0) <= budget.UsableBytes;
            status.SwapsInVram = status.Fits == true && !budget.Fits;
            if (status.SwapsInVram)
            {
                status.Warnings.Add($"{role.DisplayName} kan ikke ligge i VRAM sammen med de andre roller på {server?.Name}. Serveren skifter modellerne ud, " +
                                    "når der skiftes mellem tale og svar, og hvert skift kan tage op til et minut. Det undgås med samme model til Samtale " +
                                    "og Tale ind, mindre reserveret VRAM, mindre kontekstvinduer eller en GPU med mere VRAM.");
            }

            return status;
        }

        // De andre roller skal kunne ligge i VRAM samtidig. Modeller, der må skiftes ud, tæller ikke med.
        status.MaxContextLength = VramCalculator.MaxContextLength(Input(model), budget.UsableBytes, budget.ResidentBytes - (item.TotalBytes ?? 0),
            model.ContextLength, settings);
        status.Fits = budget.ResidentBytes <= budget.UsableBytes;
        return status;
    }

    private static VramSettingsDto Settings(GpuProfileDto profile) =>
        new() { KvCacheType = profile.KvCacheType, ParallelRequests = profile.ParallelRequests };

    private static ModelVramInputDto Input(AiServerModelDto model) => new()
    {
        SizeBytes = model.SizeBytes,
        ManualVramBytes = model.ManualVramBytes,
        ManualKvBytesPerToken = model.ManualKvBytesPerToken,
        KvLayout = model.KvLayoutJson is null ? null : JsonSerializer.Deserialize<AiKvLayoutDto>(model.KvLayoutJson, KvLayoutJsonOptions),
        MeasuredVramBytes = model.MeasuredVramBytes,
        MeasuredContextLength = model.MeasuredContextLength
    };
}
