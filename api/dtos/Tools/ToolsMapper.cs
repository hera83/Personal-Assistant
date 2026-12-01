using api.Data.Models;
using api.Managers.Tools.Dtos;

namespace api.Dtos.Tools;

public static class ToolsMapper
{
    public static List<GetAllToolsResponseDto> ToGetAllToolsResponseDtos(this List<ToolStateDto> tools) => tools.Select(x => Fill(new GetAllToolsResponseDto(), x)).ToList();

    public static List<UpdatePermissionsToolsResponseDto> ToUpdatePermissionsToolsResponseDtos(this List<ToolStateDto> tools) =>
        tools.Select(x => Fill(new UpdatePermissionsToolsResponseDto(), x)).ToList();

    public static List<UpdatePolicyToolsResponseDto> ToUpdatePolicyToolsResponseDtos(this List<ToolStateDto> tools) =>
        tools.Select(x => Fill(new UpdatePolicyToolsResponseDto(), x)).ToList();

    public static List<UpdateToolPermissionDto> ToUpdateToolPermissionDtos(this UpdatePermissionsToolsRequestDto request) =>
        request.Permissions.Select(x => new UpdateToolPermissionDto { Name = x.Name, Mode = Enum.Parse<ToolPermissionMode>(x.Mode) }).ToList();

    public static List<UpdateToolPolicyDto> ToUpdateToolPolicyDtos(this UpdatePolicyToolsRequestDto request) =>
        request.Policies.Select(x => new UpdateToolPolicyDto { Name = x.Name, DisabledForAll = x.DisabledForAll }).ToList();

    private static T Fill<T>(T dto, ToolStateDto tool) where T : ToolItemDto
    {
        dto.Name = tool.Name;
        dto.DisplayName = tool.DisplayName;
        dto.Description = tool.Description;
        dto.Source = tool.Source;
        dto.Effect = tool.Effect.ToString();
        dto.DefaultMode = tool.DefaultMode.ToString();
        dto.UserMode = tool.UserMode?.ToString();
        dto.Mode = tool.Mode.ToString();
        dto.DisabledForAll = tool.DisabledForAll;
        dto.AlwaysConfirm = tool.AlwaysConfirm;
        dto.Functions = tool.Functions;
        return dto;
    }
}
