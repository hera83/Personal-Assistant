using System.Text.RegularExpressions;
using api.Tools.Diagram.Dtos;

namespace api.Tools.Diagram;

/// <summary>
/// Gør Mermaid-koden fra modellen ren og tjekker den (step 98), så chatten kan vise den som et procesdiagram. Koden pakkes ud af en kodeblok,
/// <c>\n</c> skrevet som tekst bliver linjeskift, og en indledende <c>---</c>-blok fjernes. Første linje skal være en kendt slags diagram, koden må ikke
/// være for lang og ikke have <c>click</c>, konfiguration, HTML eller <c>javascript:</c>, og i et flowdiagram skal <c>subgraph</c> og <c>end</c> passe
/// sammen. Det er et let tjek: Mermaids tolker findes kun i browseren, som viser en fejl, hvis koden ikke kan tegnes (step 99). Alle fejl er
/// <see cref="ToolException"/> med en dansk besked, der siger, hvad modellen skal rette. Ren hjælper uden afhængigheder.
/// </summary>
public static class DiagramBuilder
{
    /// <summary>Visningens type i <see cref="DiagramDto.Type"/>.</summary>
    public const string DisplayType = "diagram";

    /// <summary>Så mange tegn koden højst har. Et diagram på mere er ikke til at læse, og et langt flow skal deles i flere diagrammer.</summary>
    public const int MaxChars = 8000;

    public const int MaxLines = 200;

    private const int MaxTitleChars = 100;

    /// <summary>Slagsen, den kanoniske skrivemåde af første ord, og slagsen på dansk. Mermaids nøgleord skiller mellem store og små bogstaver.</summary>
    private sealed record KindInfo(string Id, string Keyword, string Label);

    private static readonly KindInfo[] Kinds =
    [
        new("flowchart", "flowchart", "Flowdiagram"),
        new("flowchart", "graph", "Flowdiagram"),
        new("sequence", "sequenceDiagram", "Sekvensdiagram"),
        new("state", "stateDiagram-v2", "Tilstandsdiagram"),
        new("state", "stateDiagram", "Tilstandsdiagram"),
        new("class", "classDiagram", "Klassediagram"),
        new("class", "classDiagram-v2", "Klassediagram"),
        new("er", "erDiagram", "ER-diagram"),
        new("journey", "journey", "Brugerrejse"),
        new("gantt", "gantt", "Gantt-diagram"),
        new("mindmap", "mindmap", "Tankekort"),
        new("timeline", "timeline", "Tidslinje"),
        new("gitgraph", "gitGraph", "Git-graf"),
        new("requirement", "requirementDiagram", "Kravdiagram")
    ];

    // Diagrammer over tal hører til show_chart (step 95). Mermaid kan dem også, men tallene skrives så af modellen.
    private static readonly string[] NumberKeywords = ["pie", "xychart-beta", "xychart", "sankey-beta", "sankey", "quadrantChart", "radar-beta", "treemap-beta"];

    private static readonly Regex Fence = new(@"```[ \t]*([\w-]*)[ \t]*\n(.*?)(?:\n[ \t]*```|\z)", RegexOptions.Singleline | RegexOptions.Compiled);

    private static readonly Regex FirstWord = new(@"^([A-Za-z][\w-]*)", RegexOptions.Compiled);

    private static readonly Regex Dangerous = new(
        @"<\s*/?\s*(?:script|iframe|object|embed|img|svg|link|style|meta|form|input|video|audio)\b|javascript\s*:|data\s*:\s*text/html|\bon(?:error|load|click|mouseover)\s*=",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>Det færdige diagram og antallet af linjer.</summary>
    public sealed record Built(DiagramDto Diagram, int Lines);

    /// <summary>
    /// Tjekker og renser koden og giver diagrammet. <paramref name="title"/> er valgfri: uden den bruges <c>title</c> fra en indledende <c>---</c>-blok,
    /// ellers slagsen på dansk.
    /// </summary>
    public static Built Build(string? title, string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ToolException("Giv Mermaid-koden i code. Første linje er slagsen, fx flowchart TD, og så noderne og pilene på hver sin linje.");
        }

        var lines = Normalize(code, out var frontmatterTitle);
        if (lines.Count == 0)
        {
            throw new ToolException("Koden er tom. Skriv Mermaid-koden i code, fx flowchart TD med A[\"Start\"] --> B[\"Slut\"].");
        }

        var typeIndex = lines.FindIndex(x => x.Trim().Length > 0 && !x.TrimStart().StartsWith("%%", StringComparison.Ordinal));
        if (typeIndex < 0)
        {
            throw new ToolException("Koden har kun kommentarer. Skriv slagsen på første linje, fx flowchart TD.");
        }

        var first = lines[typeIndex].Trim();
        var kind = Recognize(first, out var canonicalFirst);
        lines[typeIndex] = canonicalFirst;

        foreach (var line in lines)
        {
            var trimmed = line.Trim();
            if (trimmed.StartsWith("%%{", StringComparison.Ordinal))
            {
                throw new ToolException("Konfiguration med %%{…}%% er ikke tilladt. Fjern linjen: udseendet bestemmer appen selv.");
            }

            if (Regex.IsMatch(trimmed, @"^click\s", RegexOptions.IgnoreCase))
            {
                throw new ToolException("click (kald og links) er ikke tilladt i et procesdiagram. Fjern linjen med click.");
            }

            if (Dangerous.IsMatch(trimmed))
            {
                throw new ToolException("Koden har HTML, javascript: eller et script, og det er ikke tilladt. Skriv kun almindelig tekst i noderne (<br/> til et linjeskift er tilladt).");
            }
        }

        var result = string.Join('\n', lines).Trim('\n');
        if (result.Length > MaxChars || lines.Count > MaxLines)
        {
            throw new ToolException($"Koden er for lang ({result.Length} tegn og {lines.Count} linjer). Højst {MaxChars} tegn og {MaxLines} linjer. " +
                                    "Gør diagrammet kortere, eller del processen i flere diagrammer med et kald af show_diagram til hvert.");
        }

        if (kind.Id == "flowchart")
        {
            var open = lines.Count(x => Regex.IsMatch(x.TrimStart(), @"^subgraph\b"));
            var close = lines.Count(x => x.Trim() == "end");
            if (open != close)
            {
                throw new ToolException($"Der er {open} subgraph, men {close} end. Hver subgraph skal lukkes med en linje, der kun har end.");
            }
        }

        var name = Title(title) ?? frontmatterTitle ?? kind.Label;
        return new Built(new DiagramDto { Title = name, Kind = kind.Id, KindLabel = kind.Label, Code = result }, lines.Count);
    }

    // Koden som linjer: kodeblokken pakket ud, linjeskift ensrettet, \n skrevet som tekst gjort til linjeskift og den indledende --- blok fjernet.
    private static List<string> Normalize(string code, out string? frontmatterTitle)
    {
        frontmatterTitle = null;
        var text = code.Replace("\r\n", "\n").Replace('\r', '\n').Replace("\uFEFF", string.Empty).Trim();

        // Modellen skriver nogle gange \n som to tegn. Har koden ingen rigtige linjeskift, er det det, der er sket.
        if (!text.Contains('\n') && text.Contains("\\n", StringComparison.Ordinal))
        {
            text = text.Replace("\\n", "\n").Replace("\\t", "  ");
        }

        var fence = Fence.Match(text);
        if (fence.Success)
        {
            text = fence.Groups[2].Value.Trim('\n', ' ', '\t');
        }

        var lines = text.Replace("\t", "  ").Split('\n').Select(x => x.TrimEnd()).ToList();
        while (lines.Count > 0 && lines[0].Trim().Length == 0)
        {
            lines.RemoveAt(0);
        }

        if (lines.Count > 0 && lines[0].Trim() == "---")
        {
            var end = lines.FindIndex(1, x => x.Trim() == "---");
            if (end > 0)
            {
                foreach (var line in lines.Skip(1).Take(end - 1))
                {
                    var match = Regex.Match(line, @"^\s*title\s*:\s*(.+?)\s*$", RegexOptions.IgnoreCase);
                    if (match.Success)
                    {
                        frontmatterTitle = Title(match.Groups[1].Value.Trim('"', '\''));
                    }
                }

                lines.RemoveRange(0, end + 1);
            }
        }

        return lines;
    }

    /// <summary>Om linjen begynder med en slags diagram, Mermaid kender og procesdiagrammet kan vise (flowchart, sequenceDiagram …).</summary>
    public static bool IsKnownStart(string firstLine)
    {
        var word = FirstWord.Match(firstLine.Trim()).Value;
        return word.Length > 0 && Kinds.Any(x => string.Equals(x.Keyword, word, StringComparison.OrdinalIgnoreCase));
    }

    private static KindInfo Recognize(string firstLine, out string canonicalFirst)
    {
        var word = FirstWord.Match(firstLine).Value;
        var info = Kinds.FirstOrDefault(x => string.Equals(x.Keyword, word, StringComparison.OrdinalIgnoreCase));
        if (info is not null)
        {
            // Nøgleordet skrives, som Mermaid vil have det (»Flowchart TD« → »flowchart TD«). graph og flowchart kræver en retning eller intet.
            canonicalFirst = info.Keyword + firstLine[word.Length..];
            return info;
        }

        if (NumberKeywords.Any(x => string.Equals(x, word, StringComparison.OrdinalIgnoreCase)))
        {
            throw new ToolException($"{word} er et diagram over tal. Tal vises med show_chart (type line, scatter eller bar), ikke med show_diagram.");
        }

        throw new ToolException($"Første linje er »{Shorten(firstLine)}«, men den skal være slagsen: flowchart TD (eller LR), sequenceDiagram, stateDiagram-v2, classDiagram, " +
                                "erDiagram, journey, gantt, mindmap, timeline, gitGraph eller requirementDiagram. Skriv kun koden i code, uden tekst omkring.");
    }

    private static string? Title(string? title)
    {
        var trimmed = title?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }

        return trimmed.Length <= MaxTitleChars ? trimmed : trimmed[..MaxTitleChars].TrimEnd() + "…";
    }

    private static string Shorten(string text) => text.Length <= 40 ? text : text[..40] + "…";
}
