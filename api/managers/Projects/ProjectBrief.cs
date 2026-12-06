using System.Globalization;
using System.Text;

namespace api.Managers.Projects;

/// <summary>
/// Projektbeskrivelsen (step 66): et Markdown-dokument i projektets mappe med faste afsnit, som assistenten læser, når der snakkes om projektet,
/// og skriver det i, som brugeren og assistenten bliver enige om. Ren hjælper uden afhængigheder: skabelonen, afsnittene og tilføjelse eller
/// udskiftning af tekst i ét afsnit, så resten af dokumentet (også det, brugeren selv har skrevet) bliver, som det er.
/// </summary>
public static class ProjectBrief
{
    public const string FileName = "Projektbeskrivelse.md";

    /// <summary>Teksten i et afsnit, der ikke har noget endnu. Den fjernes, når der kommer noget i afsnittet.</summary>
    public const string EmptySection = "Intet endnu.";

    public const string Purpose = "Formål";
    public const string Background = "Baggrund";
    public const string Goals = "Mål";
    public const string Requirements = "Krav og idéer";
    public const string Decisions = "Beslutninger";
    public const string OpenQuestions = "Åbne spørgsmål";
    public const string NextSteps = "Næste skridt";

    /// <summary>Afsnittene i den rækkefølge, skabelonen har dem. Assistenten skriver kun i dem.</summary>
    public static readonly IReadOnlyList<string> Sections = [Purpose, Background, Goals, Requirements, Decisions, OpenQuestions, NextSteps];

    /// <summary>Forklaringen under titlen: hvad filen er, og at brugeren selv kan rette den.</summary>
    public const string Intro =
        "> Projektbeskrivelsen er projektets hukommelse. Assistenten læser den, når I arbejder på projektet, og skriver det, I bliver enige om, " +
        "i afsnittene nedenfor. Du kan selv rette og tilføje i den.";

    // Andre ord, modellen eller brugeren kan bruge om et afsnit (også engelske, fordi funktionernes parametre er på engelsk).
    private static readonly Dictionary<string, string> Synonyms = new()
    {
        ["formål"] = Purpose, ["formaal"] = Purpose, ["purpose"] = Purpose, ["formålet"] = Purpose,
        ["baggrund"] = Background, ["baggrunden"] = Background, ["background"] = Background,
        ["mål"] = Goals, ["maal"] = Goals, ["målene"] = Goals, ["målsætning"] = Goals, ["målsætninger"] = Goals, ["goals"] = Goals, ["goal"] = Goals,
        ["kravogidéer"] = Requirements, ["kravogideer"] = Requirements, ["krav"] = Requirements, ["kravene"] = Requirements, ["idéer"] = Requirements,
        ["ideer"] = Requirements, ["ideerne"] = Requirements, ["idéerne"] = Requirements, ["requirements"] = Requirements, ["ideas"] = Requirements,
        ["requirementsandideas"] = Requirements,
        ["beslutninger"] = Decisions, ["beslutning"] = Decisions, ["beslutningerne"] = Decisions, ["decisions"] = Decisions, ["decision"] = Decisions,
        ["åbnespørgsmål"] = OpenQuestions, ["aabnespoergsmaal"] = OpenQuestions, ["spørgsmål"] = OpenQuestions, ["openquestions"] = OpenQuestions,
        ["questions"] = OpenQuestions,
        ["næsteskridt"] = NextSteps, ["naesteskridt"] = NextSteps, ["nextsteps"] = NextSteps, ["næstetrin"] = NextSteps
    };

    /// <summary>Den nye projektbeskrivelse: titlen, forklaringen og alle afsnit. Projektets beskrivelse bliver afsnittet Formål.</summary>
    public static string Template(string projectName, string? description)
    {
        var text = new StringBuilder();
        text.Append("# ").Append(projectName.Trim()).Append("\n\n").Append(Intro).Append('\n');
        foreach (var section in Sections)
        {
            var body = section == Purpose && !string.IsNullOrWhiteSpace(description) ? Normalize(description) : EmptySection;
            text.Append("\n## ").Append(section).Append("\n\n").Append(body).Append('\n');
        }

        return text.ToString();
    }

    /// <summary>Afsnittets navn i skabelonen ud fra det, modellen skrev (fx »decisions« eller »beslutning«), eller null, når det ikke er et af dem.</summary>
    public static string? SectionName(string? name)
    {
        var key = Key(name);
        if (key.Length == 0)
        {
            return null;
        }

        return Sections.FirstOrDefault(x => Key(x) == key) ?? Synonyms.GetValueOrDefault(key);
    }

    /// <summary>Teksten i afsnittet uden overskriften, tom, når afsnittet ikke findes eller ikke har noget endnu.</summary>
    public static string ReadSection(string markdown, string section)
    {
        var lines = Lines(markdown);
        var (start, end) = Find(lines, section);
        if (start < 0)
        {
            return string.Empty;
        }

        var body = string.Join('\n', lines[(start + 1)..end]).Trim();
        return body == EmptySection ? string.Empty : body;
    }

    /// <summary>
    /// Lægger punkterne til afsnittet som en liste (»- …«) uden dem, der allerede står der (uden forskel på store og små bogstaver, tegn og
    /// mellemrum). »Intet endnu.« fjernes. Findes afsnittet ikke, kommer det sidst i dokumentet. Added er antallet af nye punkter.
    /// </summary>
    public static (string Markdown, int Added) Add(string markdown, string section, IEnumerable<string> items)
    {
        var lines = WithSection(markdown, section);
        var (start, end) = Find(lines, section);
        var body = lines[(start + 1)..end].Where(x => x.Trim() != EmptySection).ToList();
        var known = body.Select(x => Key(Unbullet(x))).Where(x => x.Length > 0).ToHashSet();
        var added = new List<string>();
        foreach (var item in items.SelectMany(SplitItems))
        {
            var key = Key(item);
            if (key.Length > 0 && known.Add(key))
            {
                added.Add("- " + item);
            }
        }

        if (added.Count == 0)
        {
            return (markdown, 0);
        }

        while (body.Count > 0 && body[^1].Trim().Length == 0)
        {
            body.RemoveAt(body.Count - 1);
        }

        while (body.Count > 0 && body[0].Trim().Length == 0)
        {
            body.RemoveAt(0);
        }

        // En tom linje før en liste, der følger efter et afsnit med tekst, så Markdown ikke lægger punkterne ind i teksten.
        if (body.Count > 0 && !IsBullet(body[^1]))
        {
            body.Add(string.Empty);
        }

        body.AddRange(added);
        return (Join(lines, start, end, body), added.Count);
    }

    /// <summary>Skriver afsnittet om med teksten (tom tekst giver »Intet endnu.«). Findes afsnittet ikke, kommer det sidst i dokumentet.</summary>
    public static string Replace(string markdown, string section, string text)
    {
        var lines = WithSection(markdown, section);
        var (start, end) = Find(lines, section);
        var body = Normalize(text);
        return Join(lines, start, end, [.. (body.Length == 0 ? EmptySection : body).Split('\n')]);
    }

    /// <summary>Overskrifterne i dokumentet (niveau 1 og 2), til en kort oversigt, når hele teksten ikke kan være i konteksten.</summary>
    public static List<string> Headings(string markdown) =>
        [.. Lines(markdown).Where(x => x.StartsWith("# ", StringComparison.Ordinal) || x.StartsWith("## ", StringComparison.Ordinal)).Select(x => x.Trim())];

    /// <summary>Linjeskift som LF og tekst uden mellemrum i enderne.</summary>
    public static string Normalize(string? text) => (text ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n').Trim();

    // Dokumentets linjer med afsnittet: findes det ikke, kommer det sidst med skabelonens navn.
    private static List<string> WithSection(string markdown, string section)
    {
        var lines = Lines(markdown);
        if (Find(lines, section).Start >= 0)
        {
            return lines;
        }

        while (lines.Count > 0 && lines[^1].Trim().Length == 0)
        {
            lines.RemoveAt(lines.Count - 1);
        }

        lines.AddRange([string.Empty, "## " + (SectionName(section) ?? section.Trim()), string.Empty, EmptySection]);
        return lines;
    }

    // Afsnittets overskrift (»## …«) og linjen efter afsnittets sidste linje (den næste overskrift på niveau 1 eller 2 eller slutningen). Linjer
    // i en kodeblok er aldrig overskrifter.
    private static (int Start, int End) Find(List<string> lines, string section)
    {
        var wanted = Key(SectionName(section) ?? section);
        var start = -1;
        var fenced = false;
        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            if (line.TrimStart().StartsWith("```", StringComparison.Ordinal))
            {
                fenced = !fenced;
                continue;
            }

            if (fenced)
            {
                continue;
            }

            var isHeading = line.StartsWith("# ", StringComparison.Ordinal) || line.StartsWith("## ", StringComparison.Ordinal);
            if (!isHeading)
            {
                continue;
            }

            if (start >= 0)
            {
                return (start, i);
            }

            if (line.StartsWith("## ", StringComparison.Ordinal) && Key(SectionName(line[3..]) ?? line[3..]) == wanted)
            {
                start = i;
            }
        }

        return (start, start < 0 ? -1 : lines.Count);
    }

    private static string Join(List<string> lines, int start, int end, List<string> body)
    {
        var result = new List<string>(lines[..(start + 1)]) { string.Empty };
        result.AddRange(body);
        var rest = lines[end..];
        if (rest.Count > 0)
        {
            result.Add(string.Empty);
            result.AddRange(rest.SkipWhile(x => x.Trim().Length == 0));
        }

        return string.Join('\n', result).TrimEnd() + "\n";
    }

    private static List<string> Lines(string markdown) => [.. Normalize(markdown).Split('\n')];

    private static IEnumerable<string> SplitItems(string? text) =>
        Normalize(text).Split('\n').Select(Unbullet).Select(x => x.Trim()).Where(x => x.Length > 0 && x != EmptySection);

    private static bool IsBullet(string line) => Unbullet(line).Length != line.Trim().Length;

    // »- «, »* «, »• « og »1. « foran et punkt.
    private static string Unbullet(string line)
    {
        var text = line.Trim();
        if (text.Length > 1 && text[0] is '-' or '*' or '•' && text[1] == ' ')
        {
            return text[2..].Trim();
        }

        var dot = text.IndexOf(". ", StringComparison.Ordinal);
        return dot is > 0 and <= 3 && text[..dot].All(char.IsDigit) ? text[(dot + 2)..].Trim() : text;
    }

    private static string Key(string? text)
    {
        var normalized = (text ?? string.Empty).ToLower(CultureInfo.GetCultureInfo("da-DK")).Replace('é', 'e');
        return new string([.. normalized.Where(char.IsLetterOrDigit)]);
    }
}
