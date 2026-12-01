using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Infrastructure.Connections;
using api.Managers.AiServers.Dtos;
using api.Managers.AiServers.Interfaces;
using api.Repositories.AiServerModels.Interfaces;
using api.Repositories.AiServers.Dtos;
using api.Repositories.AiServers.Interfaces;
using api.Repositories.ModelOperations.Interfaces;
using api.Repositories.ModelRoles.Interfaces;
using api.Repositories.Notifications.Interfaces;

namespace api.Managers.AiServers;

/// <summary>
/// Administration af AI-servere (aiservers.md): servere, Find automatisk, modeloversigt, aktivering af modeller, modeloperationer,
/// GPU-profiler og modelroller med VRAM-budget (AiServerManager.Roles.cs).
/// Test forbindelse og statusjobbet ligger i managers/Connections/ (connections.md regel 9-10).
/// </summary>
public partial class AiServerManager(
    IAiServerRepository aiServers,
    IAiServerModelRepository aiServerModels,
    IModelOperationRepository modelOperations,
    IModelRoleRepository modelRoles,
    INotificationRepository notifications,
    AiAdapterFactory adapters) : IAiServerManager
{
    /// <summary>Find automatisk bruger samme korte timeout som adapternes ProbeAsync.</summary>
    private const int ProbeTimeoutSeconds = 5;

    public List<AiServerTypeDto> GetServerTypes() =>
        adapters.All
            .Select(x => new AiServerTypeDto { ServerType = x.ServerType, DisplayName = x.DisplayName, Capabilities = x.Capabilities, RequiresAddress = x.RequiresAddress })
            .ToList();

    public async Task<List<AiServerSummaryDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        (await aiServers.GetAllAsync(cancellationToken)).Select(ToSummary).ToList();

    public async Task<AiServerSummaryDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var server = await aiServers.GetByIdAsync(id, cancellationToken);
        return server is null ? null : ToSummary(server);
    }

    public async Task<List<AiServerProbeDto>?> DetectAsync(string baseUrl, string? apiKey, CancellationToken cancellationToken = default)
    {
        if (!ConnectionAddress.TryNormalizeHttpUrl(baseUrl, out var url))
        {
            return null;
        }

        // Alle typer prøves samtidig. En adresse, der ikke svarer som typen, giver null fra ProbeAsync.
        var connection = new AiServerConnection(url, string.IsNullOrWhiteSpace(apiKey) ? null : apiKey.Trim(), ProbeTimeoutSeconds);
        var results = await Task.WhenAll(adapters.All.Select(x => x.ProbeAsync(connection, cancellationToken)));
        return results.OfType<AiServerProbeDto>().ToList();
    }

    public async Task<SaveAiServerResultDto> CreateAsync(CreateAiServerDto dto, CancellationToken cancellationToken = default)
    {
        var invalid = Validate(dto.ServerType, dto.BaseUrl, out var serverType, out var baseUrl);
        if (invalid is not null)
        {
            return new SaveAiServerResultDto { Outcome = invalid.Value };
        }

        var server = await aiServers.CreateAsync(new CreateAiServerDto
        {
            Name = dto.Name.Trim(),
            ServerType = serverType,
            BaseUrl = baseUrl,
            ApiKey = dto.ApiKey,
            RequestTimeoutSeconds = dto.RequestTimeoutSeconds,
            IsActive = dto.IsActive,
            AllowModelManagement = dto.AllowModelManagement
        }, cancellationToken);
        return new SaveAiServerResultDto { Outcome = SaveAiServerOutcome.Success, Server = ToSummary(server) };
    }

    public async Task<SaveAiServerResultDto> UpdateAsync(Guid id, UpdateAiServerDto dto, CancellationToken cancellationToken = default)
    {
        var invalid = Validate(dto.ServerType, dto.BaseUrl, out var serverType, out var baseUrl);
        if (invalid is not null)
        {
            return new SaveAiServerResultDto { Outcome = invalid.Value };
        }

        var server = await aiServers.UpdateAsync(id, new UpdateAiServerDto
        {
            Name = dto.Name.Trim(),
            ServerType = serverType,
            BaseUrl = baseUrl,
            RequestTimeoutSeconds = dto.RequestTimeoutSeconds,
            IsActive = dto.IsActive,
            AllowModelManagement = dto.AllowModelManagement,
            ApiKeyChange = dto.ApiKeyChange,
            NewApiKey = dto.NewApiKey
        }, cancellationToken);
        return server is null
            ? new SaveAiServerResultDto { Outcome = SaveAiServerOutcome.NotFound }
            : new SaveAiServerResultDto { Outcome = SaveAiServerOutcome.Success, Server = ToSummary(server) };
    }

    public async Task<DeleteAiServerResult> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (await aiServers.GetByIdAsync(id, cancellationToken) is null)
        {
            return DeleteAiServerResult.NotFound;
        }

        if (await modelOperations.HasActiveForServerAsync(id, cancellationToken))
        {
            return DeleteAiServerResult.OperationActive;
        }

        if (await modelRoles.IsServerInUseAsync(id, cancellationToken))
        {
            return DeleteAiServerResult.UsedByRole;
        }

        // Aktiverede modeller og operationer slettes med serveren (cascade). Modellerne på selve serveren røres ikke.
        return await aiServers.DeleteAsync(id, cancellationToken) ? DeleteAiServerResult.Deleted : DeleteAiServerResult.NotFound;
    }

    private SaveAiServerOutcome? Validate(string serverType, string baseUrl, out string knownServerType, out string normalizedBaseUrl)
    {
        var adapter = adapters.Find(serverType);
        knownServerType = adapter?.ServerType ?? string.Empty;
        normalizedBaseUrl = string.Empty;
        if (adapter is null)
        {
            return SaveAiServerOutcome.UnknownServerType;
        }

        // En indbygget server (fx Piper i api) har ingen adresse. Det, der evt. er skrevet i feltet, gemmes ikke.
        if (!adapter.RequiresAddress)
        {
            return null;
        }

        if (!ConnectionAddress.TryNormalizeHttpUrl(baseUrl, out normalizedBaseUrl))
        {
            return SaveAiServerOutcome.InvalidBaseUrl;
        }

        // Alle typer undtagen den generiske gemmes med serverens rod (aiservers.md regel 20), så /v1 til sidst fjernes.
        if (knownServerType != AiServerTypes.OpenAiCompatible && normalizedBaseUrl.EndsWith("/v1", StringComparison.OrdinalIgnoreCase))
        {
            normalizedBaseUrl = normalizedBaseUrl[..^3];
        }

        return null;
    }

    private AiServerSummaryDto ToSummary(AiServerDto server)
    {
        var adapter = adapters.Find(server.ServerType);
        return new AiServerSummaryDto
        {
            Server = server,
            TypeDisplayName = adapter?.DisplayName ?? server.ServerType,
            Capabilities = adapter?.CapabilitiesFor(server.DetectedCapabilities) ?? AiServerCapabilities.None
        };
    }

    /// <summary>Serverens adapter og dekrypterede forbindelse, eller null, hvis serveren ikke findes.</summary>
    private async Task<ServerTarget?> ConnectAsync(Guid serverId, CancellationToken cancellationToken)
    {
        var connection = await aiServers.GetConnectionAsync(serverId, cancellationToken);
        if (connection is null)
        {
            return null;
        }

        var adapter = adapters.Get(connection.ServerType);
        return new ServerTarget(
            adapter,
            new AiServerConnection(connection.BaseUrl, connection.ApiKey, connection.RequestTimeoutSeconds),
            connection.AllowModelManagement,
            adapter.CapabilitiesFor(connection.DetectedCapabilities));
    }

    /// <summary>Serverens adapter og forbindelse. Capabilities er det, netop denne server kan (aiservers.md regel 21).</summary>
    private sealed record ServerTarget(IAiServerAdapter Adapter, AiServerConnection Connection, bool AllowModelManagement, AiServerCapabilities Capabilities)
    {
        public bool Can(AiServerCapabilities capability) => Capabilities.HasFlag(capability);
    }
}
