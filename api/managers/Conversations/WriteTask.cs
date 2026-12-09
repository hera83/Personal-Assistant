using System.Text.Json;
using api.Infrastructure.AiAdapters.Dtos;
using api.Tools.PersonCreating;
using api.Tools.PersonFactAdding;
using api.Tools.ProjectBriefUpdating;
using api.Tools.ProjectNoteAdding;
using api.Tools.ReminderCreating;
using api.Tools.TechnicalNotes;

namespace api.Managers.Conversations;

/// <summary>
/// En opgave om at skrive noget bestemt, som brugeren har bedt om: i en samtale i et projekt at skrive i projektbeskrivelsen (ProjectBriefTask) eller
/// tilføje en note (ProjectNoteTask, step 71), og fra step 79 at gemme en oplysning eller en teknisk note på en person (PersonWriteTask). Opgaven går
/// direkte til arbejde uden vurderingen, får skubbet Nudge, når svaret ikke har kaldt Function (eller en af AlsoDone), og har en sidste udvej, hvor
/// modellen skriver argumenterne som JSON med Schema i et skjult kald, og Parse gør dem til et kald af Function. Ren hjælper.
/// </summary>
public sealed record WriteTask(
    string Function,
    string Nudge,
    string Instruction,
    JsonElement Schema,
    int MaxTokens,
    Func<string, AiToolCallDto?> Parse)
{
    /// <summary>Andre funktioner, der også gør opgaven færdig (fx create_person, når personen ikke findes endnu). Function er altid med.</summary>
    public IReadOnlyList<string> AlsoDone { get; init; } = [];

    /// <summary>Funktioner, der hjælper med opgaven uden at gøre den færdig (fx tid og dato til en påmindelse). De vælges sammen med Function (step 93).</summary>
    public IReadOnlyList<string> Helpers { get; init; } = [];

    /// <summary>
    /// Om et spørgsmål fra modellen får lov at stå uden et kald. Ikke i en påmindelse (step 94): har beskeden et tidspunkt, er der intet at spørge om, og
    /// målingen viste »Skal den løbende påmindelse være til dig (Peter Hansen)?« i stedet for et kald. Uden tidspunkt er svaret det faste spørgsmål.
    /// </summary>
    public bool AllowsQuestion { get; init; } = true;

    public static readonly WriteTask Brief = new(
        ProjectBriefUpdatingTool.FunctionName,
        ToolRoundGuard.BriefTaskMessage,
        ProjectBriefTask.Instruction,
        ProjectBriefTask.Schema,
        ProjectBriefTask.MaxTokens,
        x => ProjectBriefTask.TryParse(x, ProjectBriefUpdatingTool.FunctionName));

    public static readonly WriteTask Note = new(
        ProjectNoteAddingTool.FunctionName,
        ToolRoundGuard.NoteTaskMessage,
        ProjectNoteTask.Instruction,
        ProjectNoteTask.Schema,
        ProjectNoteTask.MaxTokens,
        x => ProjectNoteTask.TryParse(x, ProjectNoteAddingTool.FunctionName));

    /// <summary>
    /// At gemme en oplysning om en person (step 79). En teknisk note eller en ny person med create_person gør det også, så modellen kan vælge, hvad
    /// der passer.
    /// </summary>
    public static readonly WriteTask PersonFact = new(
        PersonFactAddingTool.FunctionName,
        ToolRoundGuard.PersonFactTaskMessage,
        PersonWriteTask.FactInstruction,
        PersonWriteTask.Schema,
        PersonWriteTask.MaxTokens,
        x => PersonWriteTask.TryParse(x, PersonFactAddingTool.FunctionName))
    {
        AlsoDone = [TechnicalNotesTool.SaveFunction, PersonCreatingTool.FunctionName]
    };

    /// <summary>At gemme en teknisk note på en person (step 79), fx et id i en ekstern funktion. En oplysning eller en ny person gør det også.</summary>
    public static readonly WriteTask TechnicalNote = new(
        TechnicalNotesTool.SaveFunction,
        ToolRoundGuard.TechnicalNoteTaskMessage,
        PersonWriteTask.TechnicalInstruction,
        PersonWriteTask.Schema,
        PersonWriteTask.MaxTokens,
        x => PersonWriteTask.TryParse(x, TechnicalNotesTool.SaveFunction))
    {
        AlsoDone = [PersonFactAddingTool.FunctionName, PersonCreatingTool.FunctionName]
    };

    /// <summary>
    /// At oprette en rigtig påmindelse (step 93): »husk mig på«, »mind mig om«, »påmind mig«. Modellen får ikke remember i det svar, og tid og dato hjælper
    /// den med »i morgen kl. 9«.
    /// </summary>
    public static readonly WriteTask Reminder = new(
        ReminderCreatingTool.FunctionName,
        ToolRoundGuard.ReminderTaskMessage,
        ReminderTask.Instruction,
        ReminderTask.Schema,
        ReminderTask.MaxTokens,
        x => ReminderTask.TryParse(x, ReminderCreatingTool.FunctionName))
    {
        Helpers = ["get_current_date_time", "get_date_info", "add_to_date"],
        AllowsQuestion = false
    };

    /// <summary>Om en funktion gør opgaven færdig: Function eller en af AlsoDone.</summary>
    public bool IsDoneBy(string function) => function == Function || AlsoDone.Contains(function);

    /// <summary>
    /// Opgaven i et projekt, beskeden beder om, når dens funktion er blandt de tilgængelige (available), ellers null. Projektbeskrivelsen først, så
    /// "notér i projektbeskrivelsen, at …" skrives dér og ikke som en note.
    /// </summary>
    public static WriteTask? For(string? text, IReadOnlyCollection<string> available)
    {
        var task = ProjectBriefTask.AsksToWrite(text) ? Brief : ProjectNoteTask.AsksToAdd(text) ? Note : null;
        return task is not null && available.Contains(task.Function) ? task : null;
    }

    /// <summary>
    /// Opgaven i et projekt, et svar påstår er gjort, når dens funktion er blandt de tilgængelige, ellers null: en sætning, der siger, at noget er
    /// skrevet eller tilføjet (ProjectBriefTask.WrittenClaims), og som nævner projektbeskrivelsen eller en note. Målingen: "Jeg har tilføjet en note
    /// til projektet Vagtplanlægning: …" og "Projektbeskrivelsen er opdateret: …" uden et kald. Projektbeskrivelsen først.
    /// </summary>
    public static WriteTask? ForClaim(string text, IReadOnlyCollection<string> available)
    {
        var claims = ProjectBriefTask.WrittenClaims(text).ToList();
        var task = claims.Any(ProjectBriefTask.MentionsBrief) ? Brief : claims.Any(ProjectNoteTask.MentionsNote) ? Note : null;
        return task is not null && available.Contains(task.Function) ? task : null;
    }

    /// <summary>
    /// Om teksten siger, at det er skrevet, tilføjet eller gemt (ProjectBriefTask.ClaimsWritten og ToolRoundGuard.ClaimsSaved) eller, at en påmindelse
    /// er sat eller huskes (ToolRoundGuard.ClaimsReminder, step 93), så en påstand uden kaldet får skubbet.
    /// </summary>
    public static bool ClaimsDone(string text) =>
        ProjectBriefTask.ClaimsWritten(text) || ToolRoundGuard.ClaimsSaved(text) || ToolRoundGuard.ClaimsReminder(text);
}
