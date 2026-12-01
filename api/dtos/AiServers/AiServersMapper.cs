using api.Data.Models;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Infrastructure.Connections;
using api.Managers.AiServers.Dtos;
using api.Managers.Connections.Dtos;
using api.Repositories.AiServerModels.Dtos;
using api.Repositories.AiServers.Dtos;
using api.Repositories.ModelOperations.Dtos;

namespace api.Dtos.AiServers;

public static class AiServersMapper
{
    // Servertyper og servere
    public static List<GetTypesAiServersResponseDto> ToGetTypesAiServersResponseDtos(this List<AiServerTypeDto> types) =>
        types.Select(x => new GetTypesAiServersResponseDto
        {
            ServerType = x.ServerType,
            DisplayName = x.DisplayName,
            Capabilities = CapabilityNames(x.Capabilities),
            RequiresAddress = x.RequiresAddress
        }).ToList();

    public static List<GetAllAiServersResponseDto> ToGetAllAiServersResponseDtos(this List<AiServerSummaryDto> servers) =>
        servers.Select(x => Fill(new GetAllAiServersResponseDto(), x)).ToList();

    public static GetByIdAiServersResponseDto ToGetByIdAiServersResponseDto(this AiServerSummaryDto server) => Fill(new GetByIdAiServersResponseDto(), server);

    public static CreateAiServersResponseDto ToCreateAiServersResponseDto(this AiServerSummaryDto server) => Fill(new CreateAiServersResponseDto(), server);

    public static UpdateAiServersResponseDto ToUpdateAiServersResponseDto(this AiServerSummaryDto server) => Fill(new UpdateAiServersResponseDto(), server);

    public static CreateAiServerDto ToCreateAiServerDto(this CreateAiServersRequestDto request) => new()
    {
        Name = request.Name,
        ServerType = request.ServerType,
        BaseUrl = request.BaseUrl ?? string.Empty,
        ApiKey = string.IsNullOrWhiteSpace(request.ApiKey) ? null : request.ApiKey,
        RequestTimeoutSeconds = request.RequestTimeoutSeconds,
        IsActive = request.IsActive,
        AllowModelManagement = request.AllowModelManagement
    };

    public static UpdateAiServerDto ToUpdateAiServerDto(this UpdateAiServersRequestDto request) => new()
    {
        Name = request.Name,
        ServerType = request.ServerType,
        BaseUrl = request.BaseUrl ?? string.Empty,
        RequestTimeoutSeconds = request.RequestTimeoutSeconds,
        IsActive = request.IsActive,
        AllowModelManagement = request.AllowModelManagement,
        ApiKeyChange = Enum.Parse<SecretChange>(request.ApiKeyChange),
        NewApiKey = request.NewApiKey
    };

    public static DetectAiServersResponseDto ToDetectAiServersResponseDto(this List<AiServerProbeDto> suggestions) => new()
    {
        Suggestions = suggestions.Select(x => new DetectedServerDto
        {
            ServerType = x.ServerType,
            DisplayName = x.DisplayName,
            BaseUrl = x.BaseUrl,
            Version = x.Version,
            ModelCount = x.ModelCount
        }).ToList()
    };

    public static TestAiServersResponseDto ToTestAiServersResponseDto(this ConnectionTestResultDto result) => new()
    {
        Ok = result.Ok,
        Message = result.Message,
        Version = result.Version,
        ModelCount = result.ModelCount,
        CheckedAt = result.CheckedAt
    };

    // Modeller
    public static GetModelsAiServersResponseDto ToGetModelsAiServersResponseDto(this ModelOverviewDto overview) => new()
    {
        Server = Fill(new AiServerItemDto(), overview.Server),
        Models = overview.Models.Select(x => new ServerModelDto
        {
            Name = x.Name,
            SizeBytes = x.SizeBytes,
            ParameterSize = x.ParameterSize,
            Quantization = x.Quantization,
            Family = x.Family,
            ModifiedAt = x.ModifiedAt,
            ContextLength = x.ContextLength,
            ServerCapabilities = x.ServerCapabilities,
            IsLoaded = x.IsLoaded,
            SizeVramBytes = x.SizeVramBytes,
            LoadedSizeBytes = x.LoadedSizeBytes,
            LoadedContextLength = x.LoadedContextLength,
            LoadedUntil = x.LoadedUntil,
            EnabledModel = x.EnabledModel is null ? null : Fill(new EnabledModelDto(), x.EnabledModel)
        }).ToList(),
        MissingEnabledModels = overview.MissingEnabledModels.Select(x => Fill(new EnabledModelDto(), x)).ToList(),
        LoadedModelsKnown = overview.LoadedModelsKnown
    };

    public static List<GetEnabledModelsAiServersResponseDto> ToGetEnabledModelsAiServersResponseDtos(this List<AiServerModelDto> models) =>
        models.Select(x => Fill(new GetEnabledModelsAiServersResponseDto(), x)).ToList();

    public static GetEnabledModelAiServersResponseDto ToGetEnabledModelAiServersResponseDto(this AiServerModelDto model) =>
        Fill(new GetEnabledModelAiServersResponseDto(), model);

    public static EnableModelAiServersResponseDto ToEnableModelAiServersResponseDto(this AiServerModelDto model) =>
        Fill(new EnableModelAiServersResponseDto(), model);

    public static UpdateEnabledModelAiServersResponseDto ToUpdateEnabledModelAiServersResponseDto(this AiServerModelDto model) =>
        Fill(new UpdateEnabledModelAiServersResponseDto(), model);

    public static UpdateEnabledModelDto ToUpdateEnabledModelDto(this UpdateEnabledModelAiServersRequestDto request) => new()
    {
        UseServerCapabilities = request.UseServerCapabilities,
        Capabilities = request.Capabilities,
        ManualVramBytes = request.ManualVramBytes,
        ManualKvBytesPerToken = request.ManualKvBytesPerToken
    };

    // GPU-profil
    public static GetGpuProfileAiServersResponseDto ToGetGpuProfileAiServersResponseDto(this GpuProfileDto profile) => Fill(new GetGpuProfileAiServersResponseDto(), profile);

    public static UpdateGpuProfileAiServersResponseDto ToUpdateGpuProfileAiServersResponseDto(this GpuProfileDto profile) => Fill(new UpdateGpuProfileAiServersResponseDto(), profile);

    public static UpdateGpuProfileDto ToUpdateGpuProfileDto(this UpdateGpuProfileAiServersRequestDto request) => new()
    {
        Gpus = request.Gpus.Select(x => new GpuDto { Name = x.Name, VramBytes = x.VramBytes }).ToList(),
        ReservedVramBytes = request.ReservedVramBytes,
        KvCacheType = request.KvCacheType,
        ParallelRequests = request.ParallelRequests,
        SafetyMarginPercent = request.SafetyMarginPercent
    };

    private static T Fill<T>(T dto, GpuProfileDto profile) where T : GpuProfileItemDto
    {
        dto.AiServerId = profile.AiServerId;
        dto.ServerName = profile.ServerName;
        dto.Gpus = profile.Gpus.Select(x => new GpuItemDto { Name = x.Name, VramBytes = x.VramBytes }).ToList();
        dto.ReservedVramBytes = profile.ReservedVramBytes;
        dto.KvCacheType = profile.KvCacheType;
        dto.ParallelRequests = profile.ParallelRequests;
        dto.SafetyMarginPercent = profile.SafetyMarginPercent;
        return dto;
    }

    // Modeloperationer
    public static StartModelOperationDto ToStartModelOperationDto(this StartOperationAiServersRequestDto request, Guid userId) => new()
    {
        Kind = Enum.Parse<ModelOperationKind>(request.Kind),
        ModelName = request.ModelName,
        ConfirmModelName = request.ConfirmModelName,
        RequestedByUserId = userId
    };

    public static StartOperationAiServersResponseDto ToStartOperationAiServersResponseDto(this ModelOperationDto operation) =>
        Fill(new StartOperationAiServersResponseDto(), operation);

    public static List<GetOperationsAiServersResponseDto> ToGetOperationsAiServersResponseDtos(this List<ModelOperationDto> operations) =>
        operations.Select(x => Fill(new GetOperationsAiServersResponseDto(), x)).ToList();

    private static T Fill<T>(T dto, AiServerSummaryDto summary) where T : AiServerItemDto
    {
        var server = summary.Server;
        dto.Id = server.Id;
        dto.Name = server.Name;
        dto.ServerType = server.ServerType;
        dto.TypeDisplayName = summary.TypeDisplayName;
        dto.BaseUrl = server.BaseUrl;
        dto.HasApiKey = server.HasApiKey;
        dto.RequestTimeoutSeconds = server.RequestTimeoutSeconds;
        dto.IsActive = server.IsActive;
        dto.AllowModelManagement = server.AllowModelManagement;
        dto.LastStatus = server.LastStatus.ToString();
        dto.LastStatusMessage = server.LastStatusMessage;
        dto.LastCheckedAt = server.LastCheckedAt;
        dto.Version = server.Version;
        dto.Capabilities = CapabilityNames(summary.Capabilities);
        dto.CreatedAt = server.CreatedAt;
        dto.UpdatedAt = server.UpdatedAt;
        return dto;
    }

    private static T Fill<T>(T dto, AiServerModelDto model) where T : EnabledModelDto
    {
        dto.Id = model.Id;
        dto.AiServerId = model.AiServerId;
        dto.Name = model.Name;
        dto.Capabilities = model.Capabilities;
        dto.CapabilitiesSetManually = model.CapabilitiesSetManually;
        dto.SizeBytes = model.SizeBytes;
        dto.ParameterSize = model.ParameterSize;
        dto.Quantization = model.Quantization;
        dto.ContextLength = model.ContextLength;
        dto.ManualVramBytes = model.ManualVramBytes;
        dto.ManualKvBytesPerToken = model.ManualKvBytesPerToken;
        dto.HasKvLayout = model.KvLayoutJson is not null;
        dto.MeasuredVramBytes = model.MeasuredVramBytes;
        dto.MeasuredContextLength = model.MeasuredContextLength;
        dto.MeasuredAt = model.MeasuredAt;
        dto.CreatedAt = model.CreatedAt;
        return dto;
    }

    private static T Fill<T>(T dto, ModelOperationDto operation) where T : ModelOperationItemDto
    {
        dto.Id = operation.Id;
        dto.AiServerId = operation.AiServerId;
        dto.Kind = operation.Kind.ToString();
        dto.ModelName = operation.ModelName;
        dto.Status = operation.Status.ToString();
        dto.StatusText = operation.StatusText;
        dto.CompletedBytes = operation.CompletedBytes;
        dto.TotalBytes = operation.TotalBytes;
        dto.CancelRequested = operation.CancelRequested;
        dto.StartedAt = operation.StartedAt;
        dto.FinishedAt = operation.FinishedAt;
        dto.Error = operation.Error;
        dto.CreatedAt = operation.CreatedAt;
        return dto;
    }

    /// <summary>Kapabiliteterne som navne, fx ["ListModels", "Chat"].</summary>
    private static List<string> CapabilityNames(AiServerCapabilities capabilities) =>
        Enum.GetValues<AiServerCapabilities>()
            .Where(x => x != AiServerCapabilities.None && capabilities.HasFlag(x))
            .Select(x => x.ToString())
            .ToList();
}
