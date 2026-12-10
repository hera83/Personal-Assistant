using System.Text;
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

        // Step 100: små modeller skriver en node over flere linjer og sætter tekster med parenteser uden anførselstegn. Begge dele laves om, så koden kan tegnes.
        if (kind.Id == "flowchart")
        {
            lines = RepairFlowchart(lines, typeIndex);
        }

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

        if (kind.Id == "flowchart")
        {
            RequireBalanced(lines, typeIndex);
        }

        // Step 100: noder uden forbindelser er ikke en proces. Målingen viste et flowdiagram med fem bokse og ingen pile.
        RequireConnections(kind.Id, lines, typeIndex);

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

    // En linje, der fortsætter den forrige: begynder med en pil (»--> B«), når modellen har skrevet pilen på en ny linje.
    private static readonly Regex StartsWithArrow = new(@"^(?:-->|---|-\.->|-\.-|==>|===|--[xo]|<--|~~~|--\s)", RegexOptions.Compiled);

    // Et ord eller en linje, der ikke er en node: struktur og udseende. En node og en pil kan stå på samme linje, så de tæller som én linje.
    private static readonly Regex FlowStructure = new(@"^(?:subgraph\b|end$|direction\b|style\b|classDef\b|class\b|linkStyle\b|click\b)", RegexOptions.Compiled);

    private static readonly Regex FlowArrow = new(@"(?:--|==|-\.|~~~)", RegexOptions.Compiled);

    private static readonly Regex SequenceArrow = new(@"-{1,2}(?:>>?|[)xX])", RegexOptions.Compiled);

    // En linje, der kan høre til et flowdiagram: en pil, en node med en form lige efter id'et (A[…], A{…}, A(…), A>…), et node-id alene eller en struktur- og
    // udseendelinje. En sætning, modellen har skrevet efter koden (»Det er et diagram over processen.«), er ingen af dem.
    private static readonly Regex FlowStatement = new(
        @"\w[\[\{\(>]|^\w+;?$|^(?:subgraph|end|direction|style|classDef|class|linkStyle|click)\b|--|==|-\.|~~~", RegexOptions.Compiled);

    /// <summary>Så mange linjer en node og dens pile højst fortsætter over, før koden lades være, som den er.</summary>
    private const int MaxJoinedLines = 5;

    // Gør et flowdiagram, som små modeller skriver det, til noget Mermaid kan tegne: en node, der står over flere linjer (»A[« og teksten og »]« hver for sig),
    // og en pil på en ny linje bliver én linje, og tekster i [] og {} sættes i anførselstegn, så parenteser og tegn som > ikke bryder koden.
    private static List<string> RepairFlowchart(List<string> lines, int typeIndex)
    {
        var joined = new List<string>();
        var joinedCount = 0;
        var lastIsContent = false;
        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            var trimmed = line.Trim();
            if (i <= typeIndex || trimmed.Length == 0 || trimmed.StartsWith("%%", StringComparison.Ordinal))
            {
                joined.Add(line);
                joinedCount = 0;
                lastIsContent = false;
                continue;
            }

            line = FixStatementCommas(CloseBeforeSemicolon(line));
            trimmed = line.Trim();

            if (lastIsContent && joinedCount < MaxJoinedLines && (Depth(joined[^1]) > 0 || StartsWithArrow.IsMatch(trimmed)))
            {
                joined[^1] = joined[^1].TrimEnd() + " " + trimmed;
                joinedCount++;
                continue;
            }

            joined.Add(line);
            joinedCount = 0;
            lastIsContent = true;
        }

        TrimTrailingProse(joined, typeIndex);
        for (var i = typeIndex + 1; i < joined.Count; i++)
        {
            joined[i] = QuoteLabels(MergeQuotedItems(joined[i]));
        }

        return joined;
    }

    // Små modeller skriver et komma efter hver linje (A --> B[Tekst],) eller mellem to sætninger på samme linje (A[Start], B --> C). Mermaid vil have et
    // semikolon eller et linjeskift. Et komma sidst på linjen fjernes, og et komma lige efter en lukket node, der efterfølges af en ny sætning, bliver til et semikolon.
    // Kommaer i anførselstegn, i parenteser, i en tekst på en pil (|Ja, nej|) og i style-, classDef-, class- og linkStyle-linjer røres ikke.
    private static string FixStatementCommas(string line)
    {
        var trimmed = line.Trim();
        if (!trimmed.Contains(',') || FlowStructure.IsMatch(trimmed))
        {
            return line;
        }

        var builder = new StringBuilder(line.Length);
        var quoted = false;
        var pipe = false;
        var depth = 0;
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (c == '"')
            {
                quoted = !quoted;
            }
            else if (!quoted)
            {
                if (c is '[' or '(' or '{')
                {
                    depth++;
                }
                else if (c is ']' or ')' or '}')
                {
                    depth = Math.Max(0, depth - 1);
                }
                else if (c == '|' && depth == 0)
                {
                    pipe = !pipe;
                }
                else if (c == ',' && depth == 0 && !pipe)
                {
                    var rest = line[(i + 1)..].TrimStart();
                    var before = builder.ToString().TrimEnd();
                    if (rest.Length == 0 || rest[0] == ';')
                    {
                        continue;
                    }

                    if (before.Length > 0 && before[^1] is ']' or ')' or '}' && char.IsLetterOrDigit(rest[0]))
                    {
                        builder.Append(';');
                        continue;
                    }
                }
            }

            builder.Append(c);
        }

        return builder.ToString();
    }

    // En linje, der slutter med et semikolon, er færdig, også når modellen glemte at lukke noden (B["Tekst"; i stedet for B["Tekst"];). Parenteserne, der er åbne
    // uden for anførselstegn, lukkes lige før semikolonet. En linje med et anførselstegn, der aldrig lukkes, røres ikke.
    private static string CloseBeforeSemicolon(string line)
    {
        var trimmed = line.TrimEnd();
        if (!trimmed.EndsWith(';') || Depth(trimmed) == 0)
        {
            return line;
        }

        var open = new Stack<char>();
        var quoted = false;
        foreach (var c in trimmed)
        {
            if (c == '"')
            {
                quoted = !quoted;
            }
            else if (!quoted && c is '[' or '(' or '{')
            {
                open.Push(c);
            }
            else if (!quoted && c is ']' or ')' or '}' && open.Count > 0)
            {
                open.Pop();
            }
        }

        if (quoted || open.Count == 0)
        {
            return line;
        }

        var closers = string.Concat(open.Select(x => x switch { '[' => ']', '(' => ')', _ => '}' }));
        return trimmed[..^1] + closers + ";";
    }

    // Tekster, modellen har skrevet som en liste i stedet for én tekst (A["Første", "Anden"]), bliver til én tekst (A["Første, Anden"]).
    private static readonly Regex QuotedItems = new("(?<open>\\w[\\[\\{]\"[^\"]*)\"\\s*,\\s*\"", RegexOptions.Compiled);

    private static string MergeQuotedItems(string line)
    {
        for (var round = 0; round < 10 && QuotedItems.IsMatch(line); round++)
        {
            line = QuotedItems.Replace(line, "${open}, ");
        }

        return line;
    }

    // Hvor mange [, ( og { der er åbne i linjen, når teksten i anførselstegn ikke regnes med.
    private static int Depth(string line)
    {
        var depth = 0;
        var quoted = false;
        foreach (var c in line)
        {
            if (c == '"')
            {
                quoted = !quoted;
            }
            else if (!quoted && c is '[' or '(' or '{')
            {
                depth++;
            }
            else if (!quoted && c is ']' or ')' or '}')
            {
                depth = Math.Max(0, depth - 1);
            }
        }

        return depth;
    }

    // Sætter teksten i en node i anførselstegn, når den ikke står i dem: A[Tekst (med parenteser)] og B{Tekst > 5?}. Anførselstegn inde i teksten bliver til
    // enkelte. Former som A[[…]], A[(…)], A[/…/], A((…)) og A{{…}}, tekster, der allerede står i anførselstegn, og alt uden for noderne røres ikke.
    private static string QuoteLabels(string line)
    {
        if (!line.Contains('[') && !line.Contains('{'))
        {
            return line;
        }

        var builder = new StringBuilder(line.Length + 8);
        var i = 0;
        while (i < line.Length)
        {
            var c = line[i];
            if (c is '[' or '{' && i > 0 && i + 1 < line.Length && (char.IsLetterOrDigit(line[i - 1]) || line[i - 1] == '_'))
            {
                var next = line[i + 1];
                if (next == '"')
                {
                    // Allerede i anførselstegn: kopiér til det afsluttende.
                    var quoteEnd = line.IndexOf('"', i + 2);
                    if (quoteEnd > 0)
                    {
                        builder.Append(line, i, quoteEnd + 1 - i);
                        i = quoteEnd + 1;
                        continue;
                    }
                }
                else if ("[({/\\".IndexOf(next) < 0)
                {
                    var close = c == '[' ? ']' : '}';
                    var end = line.IndexOf(close, i + 1);
                    if (end > 0)
                    {
                        var inner = line[(i + 1)..end];
                        var clean = Regex.Replace(inner.Replace('"', '\''), @"\s+", " ").Trim();
                        if (clean.Length > 0 && inner.IndexOf(c) < 0)
                        {
                            builder.Append(c).Append('"').Append(clean).Append('"').Append(close);
                            i = end + 1;
                            continue;
                        }
                    }
                }
            }

            builder.Append(c);
            i++;
        }

        return builder.ToString();
    }

    // Fjerner de sidste linjer, der ikke er kode: tomme linjer og en sætning, modellen har skrevet efter diagrammet.
    private static void TrimTrailingProse(List<string> lines, int typeIndex)
    {
        while (lines.Count > typeIndex + 1)
        {
            var last = lines[^1].Trim();
            if (last.Length == 0 || (!last.StartsWith("%%", StringComparison.Ordinal) && !FlowStatement.IsMatch(last)))
            {
                lines.RemoveAt(lines.Count - 1);
                continue;
            }

            break;
        }
    }

    // En linje med en åben [, ( eller { er ikke færdig. Mermaid kan ikke tegne den, så modellen får at vide, hvilken linje det er, og skriver diagrammet igen.
    private static void RequireBalanced(List<string> lines, int typeIndex)
    {
        foreach (var line in lines.Skip(typeIndex + 1))
        {
            if (Depth(line) > 0)
            {
                throw new ToolException($"Linjen »{Shorten(line.Trim())}« er ikke færdig: en [, ( eller {{ er ikke lukket. Skriv hele diagrammet igen med hver node og pil færdig på sin " +
                                        "linje, fx A[\"Modtag\"] --> B[\"Godkend\"].");
            }
        }
    }

    // Et flowdiagram, et tilstandsdiagram og et sekvensdiagram med flere linjer og ingen pile er ikke en proces.
    private static void RequireConnections(string kind, List<string> lines, int typeIndex)
    {
        var body = lines.Skip(typeIndex + 1).Select(x => x.Trim()).Where(x => x.Length > 0 && !x.StartsWith("%%", StringComparison.Ordinal)).ToList();
        switch (kind)
        {
            case "flowchart" when body.Count(x => !FlowStructure.IsMatch(x)) >= 2 && !body.Any(FlowArrow.IsMatch):
                throw new ToolException("Der er ingen pile mellem noderne. Skriv en pil mellem trinene, fx A[\"Modtag\"] --> B[\"Godkend\"] --> C[\"Bogfør\"], og en forgrening " +
                                        "som B -- Ja --> C og B -- Nej --> D.");
            case "state" when body.Count >= 2 && !body.Any(x => x.Contains("-->", StringComparison.Ordinal)):
                throw new ToolException("Der er ingen overgange mellem tilstandene. Skriv dem som Ny --> Betalt, og start med [*] --> Ny.");
            case "sequence" when body.Count >= 2 && !body.Any(SequenceArrow.IsMatch):
                throw new ToolException("Der er ingen beskeder mellem deltagerne. Skriv dem som Bruger->>Web: Sender login og Web-->>Bruger: Svar.");
        }
    }

    /// <summary>Om linjen begynder med en slags diagram, Mermaid kender og procesdiagrammet kan vise (flowchart, sequenceDiagram …).</summary>
    public static bool IsKnownStart(string firstLine)
    {
        var word = FirstWord.Match(firstLine.Trim()).Value;
        return word.Length > 0 && Kinds.Any(x => string.Equals(x.Keyword, word, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Om en første linje, der ikke er skrevet færdig endnu (step 101), kan blive begyndelsen af et diagram: tomt, begyndelsen af et af nøgleordene (»flowc«) eller et
    /// nøgleord (»flowchart TD«). Bruges, mens et svar streames, så kode til et diagram ikke vises, før vi ved, om den kan vises som et diagram.
    /// </summary>
    public static bool CouldStart(string partialFirstLine)
    {
        var line = partialFirstLine.TrimStart();
        if (line.Length == 0)
        {
            return true;
        }

        if (line.Any(char.IsWhiteSpace))
        {
            return IsKnownStart(line);
        }

        return Kinds.Any(x => x.Keyword.StartsWith(line, StringComparison.OrdinalIgnoreCase));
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
