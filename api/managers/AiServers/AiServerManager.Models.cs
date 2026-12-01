using System.Text.Json;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Managers.AiServers.Dtos;
using api.Repositories.AiServerModels.Dtos;

namespace api.Managers.AiServers;

public partial class AiServerManager
{
    public async Task<ModelOverviewDto?> GetModelOverviewAsync(Guid serverId, CancellationToken cancellationToken = default)
    {
        var server = await aiServers.GetByIdAsync(serverId, cancellationToken);
        var target = server is null ? null : await ConnectAsync(serverId, cancellationToken);
        if (server is null || target is null)
        {
            return null;
        }

        var enabled = await aiServerModels.GetForServerAsync(serverId, cancellationToken);
        var canList = target.Can(AiServerCapabilities.ListModels);
        var canListLoaded = target.Can(AiServerCapabilities.LoadedModels);

        // Fejl fra serveren går videre som AiServerException (502/504), så siden kan vise dem (services.md regel 14).
        var serverModels = canList ? await target.Adapter.ListModelsAsync(target.Connection, cancellationToken) : [];
        var loaded = canListLoaded ? await target.Adapter.ListLoadedModelsAsync(target.Connection, cancellationToken) : [];

        var enabledByName = enabled.GroupBy(x => x.Name, StringComparer.Ordinal).ToDictionary(x => x.Key, x => x.First(), StringComparer.Ordinal);
        var loadedByName = loaded.GroupBy(x => x.Name, StringComparer.Ordinal).ToDictionary(x => x.Key, x => x.First(), StringComparer.Ordinal);
        var names = serverModels.Select(x => x.Name).ToHashSet(StringComparer.Ordinal);

        return new ModelOverviewDto
        {
            Server = ToSummary(server),
            Models = serverModels
                .Select(model =>
                {
                    loadedByName.TryGetValue(model.Name, out var load);
                    enabledByName.TryGetValue(model.Name, out var enabledModel);
                    return new ModelOverviewItemDto
                    {
                        Name = model.Name,
                        SizeBytes = model.SizeBytes,
                        ParameterSize = model.ParameterSize,
                        Quantization = model.Quantization,
                        Family = model.Family,
                        ModifiedAt = model.ModifiedAt,
                        ContextLength = model.ContextLength,
                        ServerCapabilities = NormalizeServerCapabilities(model.Capabilities),
                        IsLoaded = load is not null,
                        SizeVramBytes = load?.SizeVramBytes,
                        LoadedSizeBytes = load?.SizeBytes,
                        LoadedContextLength = load?.ContextLength,
                        LoadedUntil = load?.ExpiresAt,
                        EnabledModel = enabledModel
                    };
                })
                .ToList(),
            MissingEnabledModels = canList ? enabled.Where(x => !names.Contains(x.Name)).ToList() : enabled,
            LoadedModelsKnown = canListLoaded
        };
    }

    public async Task<List<AiServerModelDto>?> GetEnabledModelsAsync(Guid serverId, CancellationToken cancellationToken = default) =>
        await aiServers.GetByIdAsync(serverId, cancellationToken) is null
            ? null
            : await aiServerModels.GetForServerAsync(serverId, cancellationToken);

    public Task<AiServerModelDto?> GetEnabledModelAsync(Guid modelId, CancellationToken cancellationToken = default) =>
        aiServerModels.GetByIdAsync(modelId, cancellationToken);

    public async Task<EnableModelResultDto> EnableModelAsync(Guid serverId, string modelName, List<string> capabilities, CancellationToken cancellationToken = default)
    {
        var target = await ConnectAsync(serverId, cancellationToken);
        if (target is null)
        {
            return new EnableModelResultDto { Outcome = EnableModelOutcome.ServerNotFound };
        }

        var name = modelName.Trim();
        if (await aiServerModels.FindAsync(serverId, name, cancellationToken) is not null)
        {
            return new EnableModelResultDto { Outcome = EnableModelOutcome.AlreadyEnabled };
        }

        // Modellen skal findes på serveren. Størrelse, evner og kontekst gemmes fra serverens oplysninger.
        AiModelDto? model = null;
        if (target.Can(AiServerCapabilities.ListModels))
        {
            model = (await target.Adapter.ListModelsAsync(target.Connection, cancellationToken)).FirstOrDefault(x => x.Name == name);
            if (model is null)
            {
                return new EnableModelResultDto { Outcome = EnableModelOutcome.ModelNotOnServer };
            }
        }

        var metadata = await GetServerMetadataAsync(target, name, model, cancellationToken);
        var serverCapabilities = metadata.Capabilities;
        var manualCapabilities = NormalizeKnownCapabilities(capabilities);
        var useManual = serverCapabilities.Count == 0 && manualCapabilities.Count > 0;

        var created = await aiServerModels.CreateAsync(new CreateAiServerModelDto
        {
            AiServerId = serverId,
            Name = name,
            Capabilities = useManual ? manualCapabilities : serverCapabilities,
            CapabilitiesSetManually = useManual,
            SizeBytes = model?.SizeBytes,
            ParameterSize = model?.ParameterSize,
            Quantization = model?.Quantization,
            ContextLength = metadata.ContextLength,
            KvLayoutJson = metadata.KvLayoutJson
        }, cancellationToken);

        return created is null
            ? new EnableModelResultDto { Outcome = EnableModelOutcome.AlreadyEnabled }
            : new EnableModelResultDto { Outcome = EnableModelOutcome.Success, Model = created };
    }

    public async Task<AiServerModelDto?> UpdateEnabledModelAsync(Guid modelId, UpdateEnabledModelDto dto, CancellationToken cancellationToken = default)
    {
        var model = await aiServerModels.GetByIdAsync(modelId, cancellationToken);
        if (model is null)
        {
            return null;
        }

        List<string> capabilities;
        if (dto.UseServerCapabilities)
        {
            // Evnerne og metadata (størrelse, kontekst og KV-cachens opbygning) hentes fra serveren igen.
            var target = await ConnectAsync(model.AiServerId, cancellationToken);
            if (target is null)
            {
                return null;
            }

            var serverModel = target.Can(AiServerCapabilities.ListModels)
                ? (await target.Adapter.ListModelsAsync(target.Connection, cancellationToken)).FirstOrDefault(x => x.Name == model.Name)
                : null;
            var metadata = await GetServerMetadataAsync(target, model.Name, serverModel, cancellationToken);
            capabilities = metadata.Capabilities;
            await aiServerModels.UpdateMetadataAsync(modelId, new UpdateAiServerModelMetadataDto
            {
                SizeBytes = serverModel?.SizeBytes,
                ParameterSize = serverModel?.ParameterSize,
                Quantization = serverModel?.Quantization,
                ContextLength = metadata.ContextLength,
                KvLayoutJson = metadata.KvLayoutJson
            }, cancellationToken);
        }
        else
        {
            capabilities = NormalizeKnownCapabilities(dto.Capabilities);
        }

        return await aiServerModels.UpdateAsync(modelId, new UpdateAiServerModelDto
        {
            Capabilities = capabilities,
            CapabilitiesSetManually = !dto.UseServerCapabilities,
            ManualVramBytes = dto.ManualVramBytes is > 0 ? dto.ManualVramBytes : null,
            ManualKvBytesPerToken = dto.ManualKvBytesPerToken is > 0 ? dto.ManualKvBytesPerToken : null
        }, cancellationToken);
    }

    public async Task<DisableModelResult> DisableModelAsync(Guid modelId, CancellationToken cancellationToken = default)
    {
        // En model i en modelrolle kan ikke deaktiveres og derfor heller ikke slettes på serveren (step 06).
        if (await modelRoles.IsModelInUseAsync(modelId, cancellationToken))
        {
            return DisableModelResult.InUse;
        }

        return await aiServerModels.DeleteAsync(modelId, cancellationToken) ? DisableModelResult.Disabled : DisableModelResult.NotFound;
    }

    public async Task<ModelActionResult> UnloadModelAsync(Guid serverId, string modelName, CancellationToken cancellationToken = default)
    {
        var target = await ConnectAsync(serverId, cancellationToken);
        if (target is null)
        {
            return ModelActionResult.ServerNotFound;
        }

        if (!target.AllowModelManagement)
        {
            return ModelActionResult.ManagementDisabled;
        }

        if (!target.Can(AiServerCapabilities.UnloadModel))
        {
            return ModelActionResult.NotSupported;
        }

        await target.Adapter.UnloadModelAsync(target.Connection, modelName.Trim(), cancellationToken);
        return ModelActionResult.Success;
    }

    /// <summary>
    /// Evnerne, konteksten og KV-cachens opbygning: fra modellisten og fra modeldetaljerne, når serveren kan oplyse dem.
    /// KV-opbygningen gemmes som JSON og bruges af VramCalculator.
    /// </summary>
    private static async Task<(List<string> Capabilities, int? ContextLength, string? KvLayoutJson)> GetServerMetadataAsync(
        ServerTarget target, string modelName, AiModelDto? model, CancellationToken cancellationToken)
    {
        var capabilities = NormalizeServerCapabilities(model?.Capabilities ?? []);
        var contextLength = model?.ContextLength;
        string? kvLayoutJson = null;
        if (target.Can(AiServerCapabilities.ModelDetails))
        {
            var details = await target.Adapter.GetModelDetailsAsync(target.Connection, modelName, cancellationToken);
            if (capabilities.Count == 0)
            {
                capabilities = NormalizeServerCapabilities(details.Capabilities);
            }

            contextLength ??= details.ContextLength;
            kvLayoutJson = details.KvLayout is null ? null : JsonSerializer.Serialize(details.KvLayout, KvLayoutJsonOptions);
        }

        return (capabilities, contextLength, kvLayoutJson);
    }

    /// <summary>Serverens evner med små bogstaver og uden dubletter. Ukendte evner beholdes, så intet går tabt.</summary>
    private static List<string> NormalizeServerCapabilities(IEnumerable<string> capabilities) =>
        capabilities.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim().ToLowerInvariant()).Distinct().ToList();

    /// <summary>Evner sat i hånden: kun de kendte (AiModelCapabilities), i fast rækkefølge.</summary>
    private static List<string> NormalizeKnownCapabilities(IEnumerable<string> capabilities)
    {
        var chosen = capabilities.Select(x => x.Trim().ToLowerInvariant()).ToHashSet();
        return AiModelCapabilities.All.Where(chosen.Contains).ToList();
    }
}
