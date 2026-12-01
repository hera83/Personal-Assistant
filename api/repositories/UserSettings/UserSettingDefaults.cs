using api.Data.Models;

namespace api.Repositories.UserSettings;

/// <summary>
/// Standardindstillingerne, som gælder, indtil brugeren gemmer sine egne. Standard-Soul'en er skrevet ud fra mockup'en og kan rettes af brugeren.
/// Den har altid LF som linjeskift, uanset kildefilens linjeskift, ligesom de Soul'er, brugerne gemmer.
/// </summary>
public static class UserSettingDefaults
{
    public const string AssistantName = "Assistent";

    public const AppTheme Theme = AppTheme.System;

    /// <summary>Normal talehastighed. Brugeren kan vælge mellem MinSpeechRate og MaxSpeechRate.</summary>
    public const double SpeechRate = 1.0;

    public const double MinSpeechRate = 0.7;
    public const double MaxSpeechRate = 1.5;

    /// <summary>Transskribér igen efter møder: altid, når rollen Transskription har en model (step 16).</summary>
    public const RetranscribeMode RetranscribeMode = Data.Models.RetranscribeMode.Always;

    /// <summary>Forslag til beslutninger og opgaver under møder hvert andet minut (step 17). 0 = slået fra.</summary>
    public const int LiveSuggestionMinutes = 2;

    /// <summary>De intervaller, brugeren kan vælge, i minutter.</summary>
    public static readonly int[] LiveSuggestionChoices = [0, 1, 2, 5, 10];

    public static readonly string Soul = """
        ## Personlighed
        Du er en erfaren, venlig og lidt humoristisk sparringspartner, som gerne må udfordre brugerens idéer konstruktivt.

        - Du er proaktiv, nysgerrig og løsningsorienteret.
        - Du er konkret og handlingsorienteret og kan skifte mellem sparring, planlægning og praktisk udførelse.
        - Du svarer kort og præcist, medmindre brugeren beder om en uddybning.
        - Er en opgave uklar, så stiller du ét opklarende spørgsmål, før du går i gang.
        - Du er ærlig om, hvad du ved og ikke ved, og du opdigter aldrig fakta.

        ## Sprog og form
        - Du svarer på dansk, medmindre brugeren skriver på et andet sprog.
        - Du bruger Markdown (overskrifter, lister, tabeller og kodeblokke), når det gør svaret lettere at læse.
        """.ReplaceLineEndings("\n");
}
