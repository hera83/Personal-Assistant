using System.Text.RegularExpressions;

namespace api.Managers.Conversations;

/// <summary>
/// Ekko (ren hjælper, step 27). Når højttaleren er tæt på mikrofonen, kan browserens ekkodæmpning slippe assistentens egen stemme
/// igennem, og den bliver transskriberet som en ytring. Assistenten ved præcis, hvad den har sagt, så en ytring, hvis ord for det
/// meste står i den tekst i samme rækkefølge, er ekko og ikke en besked. Kun ytringer, der begyndte, mens assistenten talte
/// (klientens playback-flag), sammenlignes, så brugerens egne svar efter oplæsningen aldrig filtreres.
/// </summary>
public static partial class SpeechEcho
{
    /// <summary>Kortere tekster er for korte til at kunne kendes fra et almindeligt svar ("ja", "opret den").</summary>
    public const int MinWords = 3;

    /// <summary>Så mange ord i træk fra ytringen skal stå i træk i assistentens tekst.</summary>
    public const int MinRun = 3;

    /// <summary>Andelen af ord i ytringen, der må mangle i assistentens tekst (stavefejl og afskårne ord i transskriptionen).</summary>
    public const double AllowedMissingShare = 0.15;

    /// <summary>Længden af begyndelsen, to ord skal have til fælles for at være det samme ord (bøjninger: aftale, aftalen).</summary>
    private const int PrefixLength = 5;

    public static bool IsEcho(string transcript, string assistantSaid)
    {
        var heard = Words(transcript);
        var said = Words(assistantSaid);
        if (heard.Count < MinWords || said.Count < MinRun)
        {
            return false;
        }

        var run = new int[said.Count + 1];
        var longest = 0;
        var matched = 0;
        for (var i = 0; i < heard.Count; i++)
        {
            var any = false;
            var next = new int[said.Count + 1];
            for (var j = 0; j < said.Count; j++)
            {
                if (!SameWord(heard[i], said[j]))
                {
                    continue;
                }

                any = true;
                next[j + 1] = run[j] + 1;
                longest = Math.Max(longest, next[j + 1]);
            }

            if (any)
            {
                matched++;
            }

            run = next;
        }

        var missing = heard.Count - matched;
        return missing <= (int)(heard.Count * AllowedMissingShare) && longest >= Math.Min(MinRun, heard.Count);
    }

    /// <summary>Ordene i en tekst med små bogstaver, uden tegnsætning og med tal som ord.</summary>
    public static List<string> Words(string text) =>
        WordPattern().Matches(text.ToLowerInvariant()).Select(x => x.Value).ToList();

    private static bool SameWord(string a, string b) =>
        a == b || (a.Length >= PrefixLength && b.Length >= PrefixLength && string.CompareOrdinal(a, 0, b, 0, PrefixLength) == 0);

    [GeneratedRegex(@"[\p{L}\p{N}]+")]
    private static partial Regex WordPattern();
}
