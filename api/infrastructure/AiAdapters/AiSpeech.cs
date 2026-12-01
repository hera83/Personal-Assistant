namespace api.Infrastructure.AiAdapters;

/// <summary>
/// Det, tale ind og tale ud deler på tværs af managers (samtalen og Test modeller), så ordlyden kun står ét sted.
/// Instruktionen er spikets (step 02), som gav 10,9 % ordfejl med gemma4:e4b-it-qat på de danske testsætninger.
/// </summary>
public static class AiSpeech
{
    public const string Language = "da";

    /// <summary>Instruktionen til modeller, der transskriberer gennem en samtale (Ollamas /api/chat med lyden i images).</summary>
    public const string DanishTranscriptionInstructions =
        "Transskribér lyden ordret på dansk. Skriv tal med cifre. Svar kun med den transskriberede tekst.";

    /// <summary>
    /// Instruktionen, når ytringen er svaret på en bekræftelse. Korte svar som "Ja tak." blev ofte til ingenting med den almindelige
    /// instruktion (livetesten i step 12), så modellen får at vide, at der svares på et spørgsmål.
    /// </summary>
    public const string DanishAnswerTranscriptionInstructions =
        "Lyden er et kort svar på et spørgsmål, fx ja eller nej. Transskribér svaret ordret på dansk. Svar kun med den transskriberede tekst.";

    /// <summary>Sætningen, Test modeller læser op med Tale ud og transskriberer med Tale ind.</summary>
    public const string TestSentence = "Dette er en test af stemmen. Klokken er halv ti.";
}
