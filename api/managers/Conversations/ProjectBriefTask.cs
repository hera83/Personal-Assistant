using System.Text.Json;
using System.Text.RegularExpressions;
using api.Infrastructure.AiAdapters.Dtos;
using api.Managers.Projects;

namespace api.Managers.Conversations;

/// <summary>
/// Opgaver om at skrive i projektbeskrivelsen (step 71): "skriv i projektbeskrivelsen, at vi har besluttet at bruge tre skift i døgnet". Målingen
/// (gemma4:e4b-it-qat) viste, at modellen læste projektbeskrivelsen med read_file og svarede "Jeg har opdateret projektbeskrivelsen …" uden at kalde
/// update_project_brief. En sådan besked i en samtale i et projekt går derfor direkte til arbejde med et skub, der siger, hvad opgaven er
/// (ToolRoundGuard.BriefTaskMessage), en påstand om, at det er skrevet, uden kaldet får skubbet (ClaimsWritten), og har modellen stadig ikke skrevet
/// efter skubbene, skriver den afsnittet og teksten i et skjult kald med et JSON-skema (Instruction og Schema, som DocumentDraft), og samtalen kalder
/// update_project_brief med dem. Ren hjælper.
/// </summary>
public static partial class ProjectBriefTask
{
    /// <summary>Hvor meget modellen må skrive i det skjulte kald. Et afsnit og et par punkter.</summary>
    public const int MaxTokens = 512;

    /// <summary>Den skjulte instruktion (rolle bruger), når modellen ikke har skrevet i projektbeskrivelsen efter skubbene. Gemmes og vises aldrig.</summary>
    public static readonly string Instruction =
        "Skriv nu det, brugeren bad dig skrive i projektbeskrivelsen: afsnittet (" + string.Join(", ", ProjectBrief.Sections) + ") og teksten på " +
        "dansk ud fra brugerens besked, ét punkt pr. linje. Svar kun med JSON med felterne section og text.";

    public static readonly JsonElement Schema = JsonDocument.Parse($$"""
        {
          "type": "object",
          "properties": {
            "section": { "type": "string", "enum": [{{string.Join(", ", ProjectBrief.Sections.Select(x => JsonSerializer.Serialize(x)))}}] },
            "text": { "type": "string" }
          },
          "required": ["section", "text"]
        }
        """).RootElement.Clone();

    /// <summary>
    /// Om beskeden beder om at skrive i projektbeskrivelsen: den nævner projektbeskrivelsen og et udsagnsord som skriv, tilføj, notér, opdatér eller
    /// ret. Et spørgsmål, der begynder med et spørgeord ("Hvad skal vi skrive i projektbeskrivelsen?"), og en oplæsning er ikke en opgave.
    /// </summary>
    public static bool AsksToWrite(string? text) =>
        !string.IsNullOrWhiteSpace(text) && Brief().IsMatch(text) && WriteVerb().IsMatch(text) && !IsQuestionOrReadAloud(text);

    /// <summary>Om beskeden er et spørgsmål, der begynder med et spørgeord, eller beder om en oplæsning. Bruges også af ProjectNoteTask.</summary>
    public static bool IsQuestionOrReadAloud(string text) => QuestionStart().IsMatch(text) || ReadAloud().IsMatch(text);

    /// <summary>
    /// Om teksten siger, at noget er skrevet ("Jeg har opdateret projektbeskrivelsen", "Det er tilføjet under Beslutninger", "Det er noteret").
    /// Samtalen bruger det kun i en opgave om at skrive i projektbeskrivelsen uden et kald af update_project_brief. "er ikke tilføjet" tæller ikke, og
    /// et spørgsmål ("Har jeg skrevet det rigtigt?") heller ikke. Hver sætning ses for sig, så en påstand efterfulgt af et spørgsmål tæller.
    /// </summary>
    public static bool ClaimsWritten(string text) => WrittenClaims(text).Any();

    /// <summary>Sætningerne i teksten, der siger, at noget er skrevet (ClaimsWritten), uden spørgsmål.</summary>
    public static IEnumerable<string> WrittenClaims(string text) =>
        Sentence().Matches(text).Select(x => x.Value).Where(x => !x.TrimEnd().EndsWith('?') && WrittenClaim().IsMatch(x));

    /// <summary>Om teksten nævner projektbeskrivelsen ("projektbeskrivelsen", "projekt beskrivelsen" eller "projektets beskrivelse").</summary>
    public static bool MentionsBrief(string text) => Brief().IsMatch(text);

    /// <summary>
    /// Kaldet af function (update_project_brief) med afsnittet og teksten fra svaret (også i en kodeblok og med afsnittets navn bøjet eller på engelsk,
    /// ProjectBrief.SectionName) og mode "add", ellers null. Uden project, så funktionen bruger samtalens projekt.
    /// </summary>
    public static AiToolCallDto? TryParse(string text, string function)
    {
        if (DocumentDraft.ParseObject(text) is not { } root ||
            !root.TryGetProperty("section", out var sectionElement) || sectionElement.ValueKind != JsonValueKind.String ||
            !root.TryGetProperty("text", out var textElement) || textElement.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var section = ProjectBrief.SectionName(sectionElement.GetString());
        var content = textElement.GetString()?.Trim();
        return section is null || string.IsNullOrWhiteSpace(content) ? null : DocumentDraft.Call(function, new { section, text = content, mode = "add" });
    }

    [GeneratedRegex(@"\bprojekt(?:ets)?\s*-?\s*beskrivelse\w*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Brief();

    [GeneratedRegex(
        @"\b(?:skriv|skrive|skriver|tilføj|tilføje|tilføjer|notér|noter|notere|opdatér|opdater|opdatere|ret|rette|sæt|sætte|før|føre|læg|lægge|indfør|indføre|gem|gemme|husk\s+at\s+skrive)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex WriteVerb();

    [GeneratedRegex(@"^\s*(?:hvad|hvordan|hvilke|hvilket|hvilken|hvor|hvornår|hvem|hvorfor)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex QuestionStart();

    [GeneratedRegex(@"\b(?:læs|læse|oplæs)\b[^.!?]*\b(?:op|højt)\b|\boplæs", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ReadAloud();

    [GeneratedRegex(@"[^.!?\n]+[.!?]*")]
    private static partial Regex Sentence();

    [GeneratedRegex(
        @"\b(?:er|bliver|blev)\s+(?:nu\s+)?(?:tilføjet|skrevet|opdateret|registreret|noteret|indført|gemt|føjet\s+til)\b|" +
        @"\b(?:jeg\s+har|har\s+jeg)\s+(?:nu\s+|lige\s+)?(?:opdateret|tilføjet|skrevet|noteret|registreret|indført|gemt|føjet)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex WrittenClaim();
}
