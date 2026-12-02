using System.Text.RegularExpressions;

namespace api.Managers.Conversations;

/// <summary>
/// Tilsynet i værktøjsløkken (step 35). Løkken fortsætter, til modellen svarer uden kald, men en lille model holder ofte op uden at have svaret:
/// den skriver, at den vil bruge et værktøj, og kalder det ikke, den skriver selve kaldet som tekst (<c>{"tool_calls": …}</c>), den spørger om lov
/// til at slå noget op, eller den svarer slet ikke, efter at et værktøj har givet den resultatet (livetesten mod gemma4:e4b-it-qat: 16 af 30 svar
/// kaldte aldrig et værktøj, og 3 stod i stå efter et kald). Efter en runde uden kald afgør NudgeFor, om modellen er færdig. Er den ikke det, får
/// den en skjult besked, og runden køres igen (højst Tools:MaxNudgesPerAnswer gange pr. svar). Beskeden gemmes og vises aldrig.
/// Ren hjælper uden afhængigheder.
/// </summary>
public static class ToolRoundGuard
{
    /// <summary>En funktion, modellen kan kalde: dens navn og værktøjets visningsnavn (de to navne, modellen ser og skriver).</summary>
    public sealed record Offered(string Function, string DisplayName);

    /// <summary>Hvorfor runden ikke er et færdigt svar.</summary>
    public enum Reason
    {
        /// <summary>Ingen tekst og intet kald.</summary>
        Empty,

        /// <summary>Selve kaldet står som tekst (JSON eller en kaldskabelon).</summary>
        TextCall,

        /// <summary>Teksten nævner en funktion, der ikke er kaldt i svaret.</summary>
        MentionsTool,

        /// <summary>Teksten siger, at assistenten vil, skal eller kan slå noget op, uden at den gør det.</summary>
        Announces
    }

    // Skubbene (step 39) er instrukser og ikke irettesættelser. Grundlinjen i step 38 og brugerens samtale viste, at en lille model svarer på en
    // irettesættelse ("Du har ikke …") med en undskyldning ("Jeg beklager igen. Jeg har forstået instruktionen …"). Arbejdet er stille nu, så
    // teksten i en runde, der får et skub, vises ikke, men den neutrale tekst giver også et bedre svar i runden efter.

    /// <summary>Hvad modellen får at vide (skjult, rolle bruger), når den ikke har svaret, efter at den har fået resultater fra værktøjer.</summary>
    public const string AfterResultsMessage =
        "Fortsæt: brug resultaterne fra funktionerne, og skriv det endelige svar til brugeren. Mangler du noget, så kald den næste funktion med et rigtigt kald.";

    /// <summary>Hvad modellen får at vide, når den slet ikke svarede.</summary>
    public const string NoAnswerMessage =
        "Fortsæt: skriv det endelige svar til brugeren, eller kald en funktion med et rigtigt kald, hvis du har brug for en.";

    /// <summary>Hvad modellen får at vide, når den skrev om en funktion, men ikke kaldte den.</summary>
    public const string NotCalledMessage =
        "Fortsæt: kald funktionen nu med et rigtigt kald, uden at skrive om den og uden at skrive kaldet som tekst, og skriv først svaret, når du har resultatet. " +
        "Skal du ikke bruge en funktion, så skriv det endelige svar direkte.";

    /// <summary>Hvad modellen får at vide i et sidste kald uden funktioner, når den ikke selv gav et svar efter skubbene.</summary>
    public const string FinalAnswerMessage =
        "Skriv nu det endelige svar til brugeren kort ud fra resultaterne ovenfor. Kald ingen funktioner.";

    /// <summary>Det, brugeren ser, når modellen stadig er tom, efter at tilsynet har skubbet den.</summary>
    public const string NoAnswerNote = "Jeg fik ikke noget svar fra modellen. Prøv at spørge igen.";

    public const string NoAnswerAfterToolsNote = "Værktøjerne kørte, men jeg fik ikke noget svar fra modellen bagefter. Prøv at spørge igen.";

    // Selve kaldet som tekst: det, Gemma og andre skriver, når serverens skabelon ikke genkender kaldet (set i livetesten).
    private static readonly Regex TextCall = new(
        """(tool_calls?\b|tool_name\b|function_call\b|<call:|<tool_call|<execute_tool|<tool_code|<\|"\|>|"function"\s*:|"name"\s*:\s*"[A-Za-z_]+"\s*,\s*"(arguments|args|parameters)"|\b[a-z][a-z0-9_]*\{\s*[A-Za-z_]+\s*:)""",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // Assistenten siger, at den vil, skal eller kan gøre noget med et værktøj ("jeg henter", "jeg skal læse", "lad mig", "jeg kan beregne det"),
    // men ikke "jeg vil gerne hjælpe", "jeg kan se" eller "jeg kan hjælpe".
    private static readonly Regex Announcement = new(
        @"\b(?:(?:jeg|lad mig)\s+(?:lige\s+|nu\s+|så\s+)?(?:skal|vil(?!\s+gerne)|henter|læser|søger|slår|finder|beregner|regner|undersøger|tjekker|kigger|bruger|prøver|forsøger|starter|kalder)|lad mig\s+(?:lige\s+)?(?:regne|beregne|læse|finde|hente|søge|slå|tjekke|undersøge|kigge|prøve)|\bbrug af\b|jeg\s+kan\s+(?:selv\s+|godt\s+|lige\s+)?(?:beregne|regne|finde|læse|hente|søge|slå|tjekke|undersøge|kigge))\b|\bet øjeblik\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>
    /// Den skjulte besked til modellen, eller null, når runden er et færdigt svar. calledAnyTool er, om svaret allerede har kaldt et værktøj,
    /// og called er funktionerne, der er kaldt. En lang tekst er et svar og ikke en indledning.
    /// </summary>
    public static string? NudgeFor(string roundText, bool calledAnyTool, IReadOnlyCollection<Offered> offered, IReadOnlyCollection<string> called) =>
        Check(roundText, offered, called) switch
        {
            null => null,
            Reason.Empty => calledAnyTool ? AfterResultsMessage : NoAnswerMessage,
            Reason.Announces or Reason.MentionsTool or Reason.TextCall => NotCalledMessage,
            _ => null
        };

    public static Reason? Check(string roundText, IReadOnlyCollection<Offered> offered, IReadOnlyCollection<string> called)
    {
        var text = roundText.Trim();
        if (text.Length == 0)
        {
            return Reason.Empty;
        }

        if (TextCall.IsMatch(text))
        {
            return Reason.TextCall;
        }

        // En lang tekst er et svar. En indledning er kort.
        if (text.Length > 600)
        {
            return null;
        }

        if (MentionsUncalledTool(text, offered, called))
        {
            return Reason.MentionsTool;
        }

        return Announcement.IsMatch(text) ? Reason.Announces : null;
    }

    // Et visningsnavn kan være et almindeligt ord ("Familie", "Mail"), så det tæller kun sammen med et ord om værktøjer eller et kald.
    private static readonly Regex ToolWord = new(@"\b(?:værktøj\w*|funktion\w*|brug af|bruger|brug|kalder|kald\w*)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static bool MentionsUncalledTool(string text, IReadOnlyCollection<Offered> offered, IReadOnlyCollection<string> called)
    {
        var calledDisplays = offered.Where(x => called.Contains(x.Function)).Select(x => x.DisplayName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var tool in offered)
        {
            if (called.Contains(tool.Function))
            {
                continue;
            }

            if (Mentions(text, tool.Function) ||
                (tool.DisplayName.Length >= 5 && !calledDisplays.Contains(tool.DisplayName) && ToolWord.IsMatch(text) && Mentions(text, tool.DisplayName)))
            {
                return true;
            }
        }

        return false;
    }

    private static bool Mentions(string text, string name) =>
        name.Length > 0 && Regex.IsMatch(text, $@"(?<![\p{{L}}\p{{N}}_]){Regex.Escape(name)}(?![\p{{L}}\p{{N}}_])", RegexOptions.IgnoreCase);
}
