using System.Text;
using System.Text.RegularExpressions;
using api.Repositories.DocumentChunks.Dtos;

namespace api.Managers.Knowledge;

/// <summary>
/// Deler en tekstfil op i afsnit på omkring <see cref="TargetChars"/> tegn til søgning og RAG. Markdown deles ved overskrifter og
/// tomme linjer, og hvert afsnit husker stien af overskrifter over sig, fx "Ferie i Kroatien › Hotel". Så kan ord fra dokumentets
/// titel også findes i afsnittene under den. Lange afsnit deles ved sætninger. CSV deles i rækker, og hvert afsnit starter med
/// overskriftsrækken. Ren hjælper.
/// </summary>
public static partial class DocumentChunker
{
    public const int TargetChars = 1200;
    public const int MaxChars = 2000;

    /// <summary>Den længste overskrift, et afsnit kan få (kolonnen Heading).</summary>
    public const int MaxHeadingChars = 300;

    public const string HeadingSeparator = " › ";

    public static List<NewDocumentChunkDto> Split(string text, string extension)
    {
        text = text.ReplaceLineEndings("\n");
        var parts = extension == ".csv" ? SplitCsv(text) : SplitText(text, markdown: extension == ".md");
        return parts.Select((part, index) => new NewDocumentChunkDto { Ordinal = index + 1, Heading = part.Heading, Content = part.Content }).ToList();
    }

    private static List<(string? Heading, string Content)> SplitText(string text, bool markdown)
    {
        var chunks = new List<(string? Heading, string Content)>();
        var buffer = new StringBuilder();
        var hasBody = false;

        // Overskrifterne over det aktuelle sted i dokumentet med deres niveau (antal #).
        var headings = new List<(int Level, string Title)>();

        void Flush()
        {
            var content = buffer.ToString().Trim();
            if (hasBody && content.Length > 0)
            {
                chunks.Add((HeadingPath(headings), content));
            }

            buffer.Clear();
            hasBody = false;
        }

        foreach (var block in Blocks(text, markdown))
        {
            if (markdown && Heading().Match(block) is { Success: true } match)
            {
                // En ny overskrift starter et nyt afsnit, og overskriften står først i det. Overskrifter på samme eller et
                // lavere niveau (flere #) end den nye hører til det forrige afsnit og fjernes fra stien.
                Flush();
                var level = match.Groups["level"].Value.Length;
                headings.RemoveAll(x => x.Level >= level);
                headings.Add((level, match.Groups["title"].Value.Trim()));
                buffer.Append(block).Append("\n\n");
                continue;
            }

            foreach (var piece in SplitLong(block))
            {
                if (hasBody && buffer.Length + piece.Length > TargetChars)
                {
                    Flush();
                }

                buffer.Append(piece).Append("\n\n");
                hasBody = true;
            }
        }

        Flush();
        return chunks;
    }

    private static List<(string? Heading, string Content)> SplitCsv(string text)
    {
        var lines = text.Split('\n').Where(x => x.Trim().Length > 0).ToList();
        if (lines.Count == 0)
        {
            return [];
        }

        var header = lines[0];
        var chunks = new List<(string? Heading, string Content)>();
        var buffer = new StringBuilder(header);
        var rows = 0;
        foreach (var line in lines.Skip(1))
        {
            if (rows > 0 && buffer.Length + line.Length + 1 > TargetChars)
            {
                chunks.Add((null, buffer.ToString()));
                buffer.Clear().Append(header);
                rows = 0;
            }

            buffer.Append('\n').Append(line.Length > MaxChars ? line[..MaxChars] : line);
            rows++;
        }

        chunks.Add((null, buffer.ToString()));
        return chunks;
    }

    /// <summary>
    /// Overskrifterne som en sti, fx "Ferie i Kroatien › Hotel", eller null uden overskrifter. Er stien for lang, udelades de
    /// øverste overskrifter ("… › Hotel"), og en enkelt for lang overskrift afkortes.
    /// </summary>
    private static string? HeadingPath(List<(int Level, string Title)> headings)
    {
        if (headings.Count == 0)
        {
            return null;
        }

        var titles = headings.Select(x => x.Title).ToList();
        var path = string.Join(HeadingSeparator, titles);
        while (path.Length > MaxHeadingChars && titles.Count > 1)
        {
            titles.RemoveAt(0);
            path = "…" + HeadingSeparator + string.Join(HeadingSeparator, titles);
        }

        return path.Length > MaxHeadingChars ? path[..(MaxHeadingChars - 1)] + "…" : path;
    }

    /// <summary>Blokke adskilt af tomme linjer. I Markdown er en overskriftslinje altid sin egen blok.</summary>
    private static IEnumerable<string> Blocks(string text, bool markdown)
    {
        var block = new StringBuilder();
        foreach (var line in text.Split('\n'))
        {
            if (line.Trim().Length == 0 || (markdown && Heading().IsMatch(line)))
            {
                if (block.Length > 0)
                {
                    yield return block.ToString().TrimEnd();
                    block.Clear();
                }

                if (line.Trim().Length > 0)
                {
                    yield return line.TrimEnd();
                }

                continue;
            }

            block.Append(line).Append('\n');
        }

        if (block.Length > 0)
        {
            yield return block.ToString().TrimEnd();
        }
    }

    /// <summary>En blok over <see cref="MaxChars"/> tegn deles ved en sætning eller et mellemrum omkring <see cref="TargetChars"/> tegn.</summary>
    private static IEnumerable<string> SplitLong(string block)
    {
        var rest = block;
        while (rest.Length > MaxChars)
        {
            var cut = LastBreak(rest, TargetChars);
            yield return rest[..cut].Trim();
            rest = rest[cut..].TrimStart();
        }

        if (rest.Length > 0)
        {
            yield return rest;
        }
    }

    private static int LastBreak(string text, int near)
    {
        foreach (var separator in new[] { ". ", "! ", "? ", "\n", " " })
        {
            var index = text.LastIndexOf(separator, near, StringComparison.Ordinal);
            if (index > near / 2)
            {
                return index + separator.Length;
            }
        }

        return near;
    }

    [GeneratedRegex(@"^(?<level>#{1,6})\s+(?<title>.+)$")]
    private static partial Regex Heading();
}
