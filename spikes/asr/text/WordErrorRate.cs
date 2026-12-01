using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace asr.Text;

/// <summary>
/// WER (word error rate) på dansk. Kopi af spikes/tale/text/WordErrorRate.cs, så WER regnes på præcis samme måde som i tale-spiket.
/// Begge tekster normaliseres ens: små bogstaver, ingen tegnsætning,
/// tal skrevet med ord ("355" og "tre hundrede og femoghalvtreds" bliver det samme) og klokkeslæt ("14.30").
/// </summary>
public static partial class WordErrorRate
{
    public sealed record Result(int Errors, int ReferenceWords, string ReferenceNormalized, string HypothesisNormalized)
    {
        public double Wer => ReferenceWords == 0 ? 0 : (double)Errors / ReferenceWords;
    }

    public static Result Compute(string reference, string hypothesis)
    {
        var r = Normalize(reference);
        var h = Normalize(hypothesis);
        var rw = r.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var hw = h.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return new Result(Distance(rw, hw), rw.Length, r, h);
    }

    public static string Normalize(string text)
    {
        var s = text.ToLowerInvariant().Normalize(NormalizationForm.FormC);
        // Klokkeslæt 14.30 / 14:30 -> "fjorten tredive"
        s = TimeRegex().Replace(s, m => $" {DanishNumbers.ToWords(int.Parse(m.Groups[1].Value))} {DanishNumbers.ToWords(int.Parse(m.Groups[2].Value))} ");
        // Tusindtalsseparator 1.249 -> 1249
        s = ThousandsRegex().Replace(s, m => m.Value.Replace(".", string.Empty));
        // Ordenstal 3. -> 3
        s = OrdinalRegex().Replace(s, "$1 ");
        // Procent
        s = s.Replace("%", " procent ");
        s = NumberRegex().Replace(s, m => " " + DanishNumbers.ToWords(int.Parse(m.Value, CultureInfo.InvariantCulture)) + " ");
        s = PunctuationRegex().Replace(s, " ");
        s = s.Replace(" et hundrede ", " hundrede ").Replace(" et tusind ", " tusind ");
        return SpaceRegex().Replace(s, " ").Trim();
    }

    private static int Distance(string[] a, string[] b)
    {
        var d = new int[a.Length + 1, b.Length + 1];
        for (var i = 0; i <= a.Length; i++) d[i, 0] = i;
        for (var j = 0; j <= b.Length; j++) d[0, j] = j;
        for (var i = 1; i <= a.Length; i++)
        {
            for (var j = 1; j <= b.Length; j++)
            {
                var cost = a[i - 1] == b[j - 1] ? 0 : 1;
                d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + cost);
            }
        }

        return d[a.Length, b.Length];
    }

    [GeneratedRegex(@"\b(\d{1,2})[.:](\d{2})\b")]
    private static partial Regex TimeRegex();

    [GeneratedRegex(@"\b\d{1,3}(\.\d{3})+\b")]
    private static partial Regex ThousandsRegex();

    [GeneratedRegex(@"\b(\d+)\.(?=\s|$)")]
    private static partial Regex OrdinalRegex();

    [GeneratedRegex(@"\d+")]
    private static partial Regex NumberRegex();

    [GeneratedRegex(@"[^\p{L}\p{N}\s]")]
    private static partial Regex PunctuationRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex SpaceRegex();
}

/// <summary>Danske grundtal med ord (0-999.999), som de oftest skrives i transskriptioner.</summary>
public static class DanishNumbers
{
    private static readonly string[] Ones =
    [
        "nul", "en", "to", "tre", "fire", "fem", "seks", "syv", "otte", "ni", "ti",
        "elleve", "tolv", "tretten", "fjorten", "femten", "seksten", "sytten", "atten", "nitten"
    ];

    private static readonly string[] Tens = ["", "", "tyve", "tredive", "fyrre", "halvtreds", "tres", "halvfjerds", "firs", "halvfems"];

    public static string ToWords(int n)
    {
        if (n < 0) return "minus " + ToWords(-n);
        if (n < 20) return Ones[n];
        if (n < 100) return n % 10 == 0 ? Tens[n / 10] : Ones[n % 10] + "og" + Tens[n / 10];
        if (n < 1000)
        {
            var head = n / 100 == 1 ? "hundrede" : Ones[n / 100] + " hundrede";
            return n % 100 == 0 ? head : head + " og " + ToWords(n % 100);
        }

        if (n < 1_000_000)
        {
            var head = n / 1000 == 1 ? "tusind" : ToWords(n / 1000) + " tusind";
            var rest = n % 1000;
            if (rest == 0) return head;
            return rest < 100 ? head + " og " + ToWords(rest) : head + " " + ToWords(rest);
        }

        return n.ToString(CultureInfo.InvariantCulture);
    }
}
