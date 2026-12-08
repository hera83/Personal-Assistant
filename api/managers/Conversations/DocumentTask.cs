using System.Text.RegularExpressions;

namespace api.Managers.Conversations;

/// <summary>Det, en dokumentopgave beder om (step 64). Flere kan være sat.</summary>
[Flags]
public enum DocumentTaskKind
{
    None = 0,

    /// <summary>Beskeden beder om at få noget læst op (»læs planen op«, »læs det højt«, »oplæs«).</summary>
    ReadAloud = 1,

    /// <summary>Beskeden beder om at gemme noget, eller spørger, hvor noget er gemt (»gem«, »gemme«, »gemt«).</summary>
    Save = 2,

    /// <summary>Beskeden henviser til dokumenter, filer eller mapper (DocumentReference, step 43).</summary>
    Reference = 4
}

/// <summary>
/// Er brugerens besked en dokumentopgave (step 64)? Målingen 2026-12-05 viste, at vurderingen før svaret (step 40) fik modellen til at spørge, hvor et
/// dokument lå, hvad det hed, og hvad den selv skulle skrive, i stedet for at finde, læse op og gemme. En dokumentopgave går derfor direkte til arbejde.
/// Ord med ordgrænser, så »gemt« i »glemt«, »op« i »opskrift« og »gem« i »gemse« ikke tæller. »Ryd op« og »slå op« er ikke oplæsning, og at gemme
/// noget i kalenderen, hukommelsen eller arbejdsmappen er ikke at gemme et dokument. Ren hjælper uden afhængigheder.
/// </summary>
public static partial class DocumentTask
{
    /// <summary>Hvad beskeden beder om. None, når det ikke er en dokumentopgave.</summary>
    public static DocumentTaskKind Detect(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return DocumentTaskKind.None;
        }

        var kind = DocumentTaskKind.None;
        if (ReadAloud().IsMatch(text))
        {
            kind |= DocumentTaskKind.ReadAloud;
        }

        if (Save().IsMatch(text) && !OtherPlace().IsMatch(text))
        {
            kind |= DocumentTaskKind.Save;
        }

        if (DocumentReference.Refers(text))
        {
            kind |= DocumentTaskKind.Reference;
        }

        return kind;
    }

    /// <summary>
    /// Beder beskeden om at gemme noget (»gem«, »gemme«, »arkivér«), og ikke kun om, hvor noget er gemt (»Hvor har jeg gemt budgettet?«)? Bruges til
    /// skubbet til en dokumentopgave (step 65), så et spørgsmål om, hvor noget ligger, ikke får besked på at skrive og gemme en ny fil.
    /// </summary>
    public static bool AsksToSave(string? text) =>
        !string.IsNullOrWhiteSpace(text) && SaveRequest().IsMatch(text) && !OtherPlace().IsMatch(text);

    // »læs/læse/læser … op/højt« i samme sætning (højst 80 tegn imellem), »oplæs …« og »højtlæs …«. »op« efter »ryd«, »slå«, »gå« osv. er ikke oplæsning.
    [GeneratedRegex(
        @"\blæs(?:e|er)?\b[^.!?\n]{0,80}?(?<!\b(?:ryd|rydde|slå|slå det|gå|stå|giv|ringe?|følg|hold|tag|sæt|skriv|sig) )\b(?:op|højt)\b" +
        @"|\boplæs(?:e|er|es|ning|ningen)?\b|\bhøjtlæs\w*",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ReadAloud();

    [GeneratedRegex(@"\bgem(?:me|mer|mes|t)?\b|\barkiv(?:er|ér|ere)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Save();

    [GeneratedRegex(@"\bgem(?:me|mer|mes)?\b|\barkiv(?:er|ér|ere)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SaveRequest();

    // Steder, der ikke er dokumenterne: så er »gem« en anden funktion (kalenderen, hukommelsen, påmindelser, arbejdsmappen og fra step 79
    // personregistret, en personregistrering og en teknisk note).
    [GeneratedRegex(
        @"\b(?:kalender\w*|aftale\w*|påmind\w*|hukommelse\w*|husk\w*|arbejdsmappe\w*|kladde\w*|person\s*-?\s*regist\w*|personkort\w*|tekniske?\s+note\w*)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex OtherPlace();
}
