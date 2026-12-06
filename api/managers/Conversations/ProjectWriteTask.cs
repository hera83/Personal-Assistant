using System.Text.Json;
using api.Infrastructure.AiAdapters.Dtos;
using api.Tools.ProjectBriefUpdating;
using api.Tools.ProjectNoteAdding;

namespace api.Managers.Conversations;

/// <summary>
/// En opgave om at skrive noget i projektet i en samtale i et projekt (step 71): at skrive i projektbeskrivelsen (ProjectBriefTask) eller at tilføje
/// en note (ProjectNoteTask). Begge går direkte til arbejde uden vurderingen, får skubbet Nudge, når svaret ikke har kaldt Function, og har en sidste
/// udvej, hvor modellen skriver argumenterne som JSON med Schema i et skjult kald, og Parse gør dem til et kald af Function. Ren hjælper.
/// </summary>
public sealed record ProjectWriteTask(
    string Function,
    string Nudge,
    string Instruction,
    JsonElement Schema,
    int MaxTokens,
    Func<string, AiToolCallDto?> Parse)
{
    public static readonly ProjectWriteTask Brief = new(
        ProjectBriefUpdatingTool.FunctionName,
        ToolRoundGuard.BriefTaskMessage,
        ProjectBriefTask.Instruction,
        ProjectBriefTask.Schema,
        ProjectBriefTask.MaxTokens,
        x => ProjectBriefTask.TryParse(x, ProjectBriefUpdatingTool.FunctionName));

    public static readonly ProjectWriteTask Note = new(
        ProjectNoteAddingTool.FunctionName,
        ToolRoundGuard.NoteTaskMessage,
        ProjectNoteTask.Instruction,
        ProjectNoteTask.Schema,
        ProjectNoteTask.MaxTokens,
        x => ProjectNoteTask.TryParse(x, ProjectNoteAddingTool.FunctionName));

    /// <summary>
    /// Opgaven, beskeden beder om, når dens funktion er blandt de tilgængelige (available), ellers null. Projektbeskrivelsen først, så "notér i
    /// projektbeskrivelsen, at …" skrives dér og ikke som en note.
    /// </summary>
    public static ProjectWriteTask? For(string? text, IReadOnlyCollection<string> available)
    {
        var task = ProjectBriefTask.AsksToWrite(text) ? Brief : ProjectNoteTask.AsksToAdd(text) ? Note : null;
        return task is not null && available.Contains(task.Function) ? task : null;
    }

    /// <summary>
    /// Opgaven, et svar påstår er gjort, når dens funktion er blandt de tilgængelige, ellers null: en sætning, der siger, at noget er skrevet eller
    /// tilføjet (ProjectBriefTask.WrittenClaims), og som nævner projektbeskrivelsen eller en note. Målingen: "Jeg har tilføjet en note til projektet
    /// Vagtplanlægning: …" og "Projektbeskrivelsen er opdateret: …" uden et kald. Projektbeskrivelsen først.
    /// </summary>
    public static ProjectWriteTask? ForClaim(string text, IReadOnlyCollection<string> available)
    {
        var claims = ProjectBriefTask.WrittenClaims(text).ToList();
        var task = claims.Any(ProjectBriefTask.MentionsBrief) ? Brief : claims.Any(ProjectNoteTask.MentionsNote) ? Note : null;
        return task is not null && available.Contains(task.Function) ? task : null;
    }

    /// <summary>Om teksten siger, at det er skrevet eller tilføjet (ProjectBriefTask.ClaimsWritten), så en påstand uden kaldet får skubbet.</summary>
    public static bool ClaimsDone(string text) => ProjectBriefTask.ClaimsWritten(text);
}
