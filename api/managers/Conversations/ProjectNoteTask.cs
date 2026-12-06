using System.Text.Json;
using System.Text.RegularExpressions;
using api.Infrastructure.AiAdapters.Dtos;

namespace api.Managers.Conversations;

/// <summary>
/// Opgaver om at tilføje en note i projektet (step 71): "tilføj en note om, at jeg skal ringe til tillidsmanden på mandag". Målingen
/// (gemma4:e4b-it-qat) viste, at modellen svarede "Du er blevet mindet om, at du skal ringe …" uden at kalde add_project_note, også efter de to
/// generelle skub. En sådan besked i en samtale i et projekt får derfor det samme som en opgave om at skrive i projektbeskrivelsen
/// (ProjectWriteTask): et skub, der siger, hvad opgaven er (ToolRoundGuard.NoteTaskMessage), og, når modellen stadig ikke har kaldt efter skubbene,
/// en note skrevet som JSON i et skjult kald (Instruction og Schema), som samtalen kalder add_project_note med. Ren hjælper.
/// </summary>
public static partial class ProjectNoteTask
{
    /// <summary>Hvor meget modellen må skrive i det skjulte kald. En kort note.</summary>
    public const int MaxTokens = 256;

    /// <summary>Den skjulte instruktion (rolle bruger), når modellen ikke har tilføjet noten efter skubbene. Gemmes og vises aldrig.</summary>
    public const string Instruction =
        "Skriv nu den note, brugeren bad dig tilføje i projektet: kort og på dansk ud fra brugerens besked. Svar kun med JSON med feltet text.";

    public static readonly JsonElement Schema = JsonDocument.Parse("""
        {
          "type": "object",
          "properties": { "text": { "type": "string" } },
          "required": ["text"]
        }
        """).RootElement.Clone();

    /// <summary>
    /// Om beskeden beder om at tilføje en note: ordet note eller notat og et udsagnsord som tilføj, skriv, lav, opret eller gem, eller "notér, at …"
    /// først i beskeden. Et spørgsmål, der begynder med et spørgeord ("Hvilke noter har vi?"), og en oplæsning er ikke en opgave. Samtalen spørger
    /// først om projektbeskrivelsen (ProjectBriefTask), så "notér i projektbeskrivelsen, at …" skrives dér.
    /// </summary>
    public static bool AsksToAdd(string? text) =>
        !string.IsNullOrWhiteSpace(text) && (Note().IsMatch(text) && AddVerb().IsMatch(text) || NoteVerbFirst().IsMatch(text)) &&
        !ProjectBriefTask.IsQuestionOrReadAloud(text);

    /// <summary>Om teksten nævner en note eller et notat.</summary>
    public static bool MentionsNote(string text) => Note().IsMatch(text);

    /// <summary>Kaldet af function (add_project_note) med noten fra svaret (også i en kodeblok), ellers null. Uden project, så samtalens projekt bruges.</summary>
    public static AiToolCallDto? TryParse(string text, string function)
    {
        if (DocumentDraft.ParseObject(text) is not { } root || !root.TryGetProperty("text", out var element) || element.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var note = element.GetString()?.Trim();
        return string.IsNullOrWhiteSpace(note) ? null : DocumentDraft.Call(function, new { text = note });
    }

    [GeneratedRegex(@"\b(?:note|noten|noter|noterne|notat|notatet|notater|notaterne)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Note();

    [GeneratedRegex(@"\b(?:tilføj|tilføje|tilføjer|skriv|skrive|skriver|lav|lave|laver|opret|oprette|gem|gemme|sæt|sætte|læg|lægge)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AddVerb();

    [GeneratedRegex(@"^\s*(?:(?:kan|vil|gider)\s+du\s+)?(?:notér|noter|notere)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NoteVerbFirst();
}
