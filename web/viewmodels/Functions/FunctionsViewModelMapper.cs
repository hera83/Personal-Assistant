using Microsoft.AspNetCore.Mvc.Rendering;
using web.Services.AssistantApi.Dtos.Tools;

namespace web.ViewModels.Functions;

public static class FunctionsViewModelMapper
{
    private static readonly (string Value, string Label)[] Modes =
    [
        (ToolModes.Allow, "Tillad automatisk"),
        (ToolModes.Ask, "Spørg altid"),
        (ToolModes.Off, "Slået fra")
    ];

    public static IndexFunctionsViewModel ToIndexFunctionsViewModel(this List<ToolDto> tools, bool isAdmin, string? message) => new()
    {
        IsAdmin = isAdmin,
        Message = message,
        Tools = tools.Select(x =>
        {
            // Brugerens eget valg vises, også når en administrator har slået værktøjet fra for alle.
            var mode = x.AlwaysConfirm && (x.UserMode ?? x.DefaultMode) == ToolModes.Allow ? ToolModes.Ask : x.UserMode ?? x.DefaultMode;
            return new FunctionItemViewModel
            {
                Name = x.Name,
                DisplayName = x.DisplayName,
                Description = x.Description,
                SourceText = x.Source is null ? null : $"Fra {x.Source}",
                Changes = x.Effect == "Change",
                EffectText = x.Effect == "Change" ? "Ændrer, sletter eller sender" : "Læser",
                Mode = mode,
                DisabledForAll = x.DisabledForAll,
                DefaultText = x.AlwaysConfirm ? "Spørger altid, fordi den sender eller sletter noget" : $"Standard: {Label(x.DefaultMode)}",
                AlwaysConfirm = x.AlwaysConfirm,
                ModeOptions = ModeOptions(mode, x.AlwaysConfirm)
            };
        }).ToList()
    };

    /// <summary>Fylder visningsfelterne igen, når formularen vises igen efter en fejl (controllers.md regel 33).</summary>
    public static void Refill(this IndexFunctionsViewModel model, List<ToolDto> tools, bool isAdmin)
    {
        var fresh = tools.ToIndexFunctionsViewModel(isAdmin, null);
        model.IsAdmin = isAdmin;
        foreach (var item in model.Tools)
        {
            var source = fresh.Tools.FirstOrDefault(x => x.Name == item.Name);
            item.DisplayName = source?.DisplayName ?? item.Name;
            item.Description = source?.Description ?? string.Empty;
            item.SourceText = source?.SourceText;
            item.EffectText = source?.EffectText ?? string.Empty;
            item.Changes = source?.Changes ?? false;
            item.DefaultText = source?.DefaultText ?? string.Empty;
            item.AlwaysConfirm = source?.AlwaysConfirm ?? false;
            item.ModeOptions = ModeOptions(item.Mode, item.AlwaysConfirm);
            if (!isAdmin)
            {
                item.DisabledForAll = source?.DisabledForAll ?? false;
            }
        }
    }

    public static UpdateToolPermissionsRequestDto ToUpdateToolPermissionsRequestDto(this IndexFunctionsViewModel model) => new()
    {
        Permissions = model.Tools.Select(x => new ToolPermissionDto { Name = x.Name, Mode = x.Mode }).ToList()
    };

    public static UpdateToolPolicyRequestDto ToUpdateToolPolicyRequestDto(this IndexFunctionsViewModel model) => new()
    {
        Policies = model.Tools.Select(x => new ToolPolicyDto { Name = x.Name, DisabledForAll = x.DisabledForAll }).ToList()
    };

    private static List<SelectListItem> ModeOptions(string selected, bool alwaysConfirm) =>
        Modes.Where(x => !alwaysConfirm || x.Value != ToolModes.Allow).Select(x => new SelectListItem(x.Label, x.Value, x.Value == selected)).ToList();

    private static string Label(string mode) => Modes.FirstOrDefault(x => x.Value == mode).Label ?? mode;
}
