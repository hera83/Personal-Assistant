using api.Managers.Tools.Dtos;
using api.Managers.Tools.Interfaces;
using api.Repositories.ToolPermissions.Dtos;
using api.Repositories.ToolPermissions.Interfaces;
using api.Tools;

namespace api.Managers.Tools;

/// <summary>Værktøjerne i ToolRegistry med tilladelserne fra IToolPermissionRepository (tools.md regel 8).</summary>
public class ToolManager(ToolRegistry registry, IToolPermissionRepository permissions) : IToolManager
{
    public async Task<List<ToolStateDto>> GetToolsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var mine = (await permissions.GetForUserAsync(userId, cancellationToken)).ToDictionary(x => x.ToolName, x => x.Mode);
        var disabled = (await permissions.GetDisabledForAllAsync(cancellationToken)).ToHashSet();
        return (await registry.GetAllAsync(cancellationToken)).Select(tool =>
        {
            var userMode = mine.TryGetValue(tool.Name, out var mode) ? mode : (Data.Models.ToolPermissionMode?)null;
            var disabledForAll = disabled.Contains(tool.Name);
            return new ToolStateDto
            {
                Name = tool.Name,
                DisplayName = tool.DisplayName,
                Description = tool.Description,
                Source = tool.Source,
                Effect = tool.Effect,
                DefaultMode = tool.DefaultMode,
                UserMode = userMode,
                Mode = ToolPermissionRules.Effective(tool.DefaultMode, userMode, disabledForAll, tool.AlwaysConfirm),
                DisabledForAll = disabledForAll,
                AlwaysConfirm = tool.AlwaysConfirm,
                Functions = tool.Functions.Select(x => x.Name).ToList()
            };
        }).ToList();
    }

    public async Task<UpdateToolsResultDto> UpdatePermissionsAsync(Guid userId, List<UpdateToolPermissionDto> updates, CancellationToken cancellationToken = default)
    {
        var tools = (await registry.GetAllAsync(cancellationToken)).ToDictionary(x => x.Name);
        var unknown = updates.Where(x => !tools.ContainsKey(x.Name)).Select(x => x.Name).Distinct().ToList();
        if (unknown.Count > 0)
        {
            return new UpdateToolsResultDto { UnknownTools = unknown };
        }

        // Standarden gemmes ikke, så den stadig gælder, hvis den ændres senere. Et værktøj, der altid spørger, gemmer Tillad automatisk som
        // Spørg altid (ToolPermissionRules.Effective).
        await permissions.SetForUserAsync(userId, updates.Select(x =>
        {
            var mode = tools[x.Name].AlwaysConfirm && x.Mode == Data.Models.ToolPermissionMode.Allow ? Data.Models.ToolPermissionMode.Ask : x.Mode;
            return new SetToolPermissionDto { ToolName = x.Name, Mode = mode == tools[x.Name].DefaultMode ? null : mode };
        }).ToList(), cancellationToken);
        return new UpdateToolsResultDto { Tools = await GetToolsAsync(userId, cancellationToken) };
    }

    public async Task<UpdateToolsResultDto> UpdatePolicyAsync(Guid userId, List<UpdateToolPolicyDto> policies, CancellationToken cancellationToken = default)
    {
        var tools = (await registry.GetAllAsync(cancellationToken)).ToDictionary(x => x.Name);
        var unknown = policies.Where(x => !tools.ContainsKey(x.Name)).Select(x => x.Name).Distinct().ToList();
        if (unknown.Count > 0)
        {
            return new UpdateToolsResultDto { UnknownTools = unknown };
        }

        await permissions.SetDisabledForAllAsync(policies.Select(x => new SetToolPolicyDto { ToolName = x.Name, DisabledForAll = x.DisabledForAll }).ToList(),
            cancellationToken);
        return new UpdateToolsResultDto { Tools = await GetToolsAsync(userId, cancellationToken) };
    }
}
