using api.Data.Models;

namespace api.Tools;

/// <summary>Tilladelserne for værktøjer (tools.md regel 8-11). Ren hjælper.</summary>
public static class ToolPermissionRules
{
    /// <summary>Standarden ud fra virkningen: Read giver Tillad automatisk og Change Spørg altid. Et værktøj kan have en anden (ITool.DefaultMode).</summary>
    public static ToolPermissionMode Default(ToolEffect effect) =>
        effect == ToolEffect.Read ? ToolPermissionMode.Allow : ToolPermissionMode.Ask;

    /// <summary>
    /// Slået fra for alle vinder. Ellers brugerens valg, ellers værktøjets standard (ITool.DefaultMode). Et værktøj, der altid spørger
    /// (ITool.AlwaysConfirm), kan ikke tillades automatisk: Tillad automatisk bliver til Spørg altid.
    /// </summary>
    public static ToolPermissionMode Effective(ToolPermissionMode defaultMode, ToolPermissionMode? userMode, bool disabledForAll, bool alwaysConfirm = false)
    {
        var mode = disabledForAll ? ToolPermissionMode.Off : userMode ?? defaultMode;
        return alwaysConfirm && mode == ToolPermissionMode.Allow ? ToolPermissionMode.Ask : mode;
    }

    /// <summary>
    /// Spørg altid, eller et ændrende værktøj i en samtale, der har fået indhold udefra (prompt injection). Et værktøj, som en administrator
    /// har aktiveret enkeltvis (confirmAfterExternalContent = false, ITool.ConfirmAfterExternalContent), spørger kun, når mode er Spørg altid.
    /// </summary>
    public static bool RequiresConfirmation(ToolEffect effect, ToolPermissionMode mode, bool hasExternalContent, bool confirmAfterExternalContent = true) =>
        mode == ToolPermissionMode.Ask || (confirmAfterExternalContent && effect == ToolEffect.Change && hasExternalContent);
}
