using api.Managers.AiServers.Dtos;
using api.Managers.Embeddings.Dtos;
using api.Repositories.ModelRoles.Dtos;

namespace api.Dtos.ModelRoles;

public static class ModelRolesMapper
{
    public static GetOverviewModelRolesResponseDto ToGetOverviewModelRolesResponseDto(this RolesOverviewDto overview) =>
        Fill(new GetOverviewModelRolesResponseDto(), overview);

    public static SaveModelRolesResponseDto ToSaveModelRolesResponseDto(this RolesOverviewDto overview) =>
        Fill(new SaveModelRolesResponseDto(), overview);

    public static GetEmbeddingStatusModelRolesResponseDto ToGetEmbeddingStatusModelRolesResponseDto(this EmbeddingStatusDto status) => new()
    {
        HasRole = status.HasRole,
        ModelName = status.ModelName,
        Available = status.Available,
        Done = status.Done,
        Total = status.Total,
        Types = status.Types.Select(x => new EmbeddingTypeDto { Type = x.Type, Done = x.Done, Total = x.Total }).ToList()
    };

    public static List<SetModelRoleDto> ToSetModelRoleDtos(this SaveModelRolesRequestDto request) =>
        request.Roles.Select(x => new SetModelRoleDto
        {
            Role = x.Role,
            AiServerModelId = x.AiServerModelId,
            ContextLength = x.ContextLength,
            KeepAlive = x.KeepAlive
        }).ToList();

    public static List<TestModelRolesResponseDto> ToTestModelRolesResponseDtos(this List<RoleTestResultDto> results) =>
        results.Select(x => new TestModelRolesResponseDto
        {
            Role = x.Role,
            DisplayName = x.DisplayName,
            ModelName = x.ModelName,
            Ok = x.Ok,
            Error = x.Error,
            Seconds = x.Seconds,
            LoadSeconds = x.LoadSeconds,
            TokensPerSecond = x.TokensPerSecond,
            ContextLength = x.ContextLength,
            MeasuredVramBytes = x.MeasuredVramBytes,
            FullyInVram = x.FullyInVram,
            EstimatedVramBytes = x.EstimatedVramBytes,
            ToolsOk = x.ToolsOk,
            ToolsError = x.ToolsError,
            Transcript = x.Transcript
        }).ToList();

    private static T Fill<T>(T dto, RolesOverviewDto overview) where T : ModelRolesOverviewDto
    {
        dto.Roles = overview.Roles.Select(x => new RoleItemDto
        {
            Role = x.Role,
            DisplayName = x.DisplayName,
            Description = x.Description,
            RequiredCapability = x.RequiredCapability,
            UsesContextWindow = x.UsesContextWindow,
            AiServerModelId = x.AiServerModelId,
            ModelName = x.ModelName,
            AiServerId = x.AiServerId,
            ServerName = x.ServerName,
            ContextLength = x.ContextLength,
            KeepAlive = x.KeepAlive,
            ModelMaxContextLength = x.ModelMaxContextLength,
            MaxContextLength = x.MaxContextLength,
            FixedContext = x.FixedContext,
            Fits = x.Fits,
            SwapsInVram = x.SwapsInVram,
            Warnings = x.Warnings
        }).ToList();
        dto.Models = overview.Models.Select(x => new RoleModelDto
        {
            Id = x.Id,
            Name = x.Name,
            AiServerId = x.AiServerId,
            ServerName = x.ServerName,
            Capabilities = x.Capabilities,
            ContextLength = x.ContextLength,
            FixedContext = x.FixedContext,
            CanKeepLoaded = x.CanKeepLoaded
        }).ToList();
        dto.Budgets = overview.Budgets.Select(x => new BudgetDto
        {
            AiServerId = x.AiServerId,
            ServerName = x.ServerName,
            HasGpuProfile = x.HasGpuProfile,
            GpuSummary = x.GpuSummary,
            TotalVramBytes = x.TotalVramBytes,
            ReservedVramBytes = x.ReservedVramBytes,
            SafetyMarginPercent = x.SafetyMarginPercent,
            UsableBytes = x.UsableBytes,
            UsedBytes = x.UsedBytes,
            Incomplete = x.Incomplete,
            Fits = x.Fits,
            SwapRequired = x.SwapRequired,
            Models = x.Items.Select(i => new BudgetModelDto
            {
                AiServerModelId = i.AiServerModelId,
                ModelName = i.ModelName,
                Roles = i.Roles,
                ContextLength = i.ContextLength,
                Source = i.Source.ToString(),
                BaseBytes = i.BaseBytes,
                KvBytes = i.KvBytes,
                TotalBytes = i.TotalBytes,
                Swappable = i.Swappable,
                MeasuredVramBytes = i.MeasuredVramBytes,
                MeasuredContextLength = i.MeasuredContextLength,
                EstimatedAtMeasuredBytes = i.EstimatedAtMeasuredBytes
            }).ToList()
        }).ToList();
        return dto;
    }
}
