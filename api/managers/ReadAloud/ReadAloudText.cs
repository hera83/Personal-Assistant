using api.Extensions;
using api.Managers.Conversations;
using api.Managers.ReadAloud.Dtos;

namespace api.Managers.ReadAloud;

/// <summary>
/// Et Markdown-dokument som sætninger til oplæsning (step 56). Ren hjælper ovenpå <see cref="MarkdownReader"/>: overskrifter læses som en
/// sætning med en pause efter, punkter i lister og afsnit deles i sætninger, en tabel læses række for række som "kolonne: værdi", en kodeblok
/// nævnes kun, og et link læses som sin tekst. Det, der kun er til at se på (fremhævning, adresser, kildehenvisninger og emojis), fjernes af
/// <see cref="SpeechText.FromMarkdown"/>, ligesom i svarene. Hver sætning får også det, stemmen siger (<see cref="SpeechNormalizer"/>,
/// step 57): forkortelser skrevet ud, tal som ord og tegn som pauser.
/// </summary>
public static class ReadAloudText
{
    /// <summary>Pausen efter en overskrift.</summary>
    public const int HeadingPauseMs = 700;

    /// <summary>Pausen efter et afsnit, en tabel og en kodeblok.</summary>
    public const int ParagraphPauseMs = 350;

    /// <summary>Pausen efter et punkt i en liste.</summary>
    public const int ListItemPauseMs = 200;

    /// <summary>Det, der siges i stedet for en kodeblok.</summary>
    public const string CodeBlockText = "Her er en kodeblok, som springes over.";

    /// <summary>
    /// Dokumentets sætninger i rækkefølge. Tom, når der intet er at læse op. <paramref name="abbreviations"/> er forkortelserne, der skrives
    /// ud (standard: de indbyggede).
    /// </summary>
    public static List<ReadAloudSentenceDto> Sentences(string markdown, SpeechAbbreviationMatcher? abbreviations = null)
    {
        var sentences = new List<ReadAloudSentenceDto>();
        foreach (var block in MarkdownReader.Read(markdown))
        {
            switch (block.Kind)
            {
                case MarkdownBlockKind.Heading:
                    var heading = SpeechText.FromMarkdown(block.Text);
                    if (heading.Length > 0)
                    {
                        // Lige efter en overskrift kommer en pause. En overskrift lige efter et afsnit får også pausen før sig.
                        AddPause(sentences, ParagraphPauseMs);
                        sentences.Add(new ReadAloudSentenceDto { Text = heading, PauseAfterMs = HeadingPauseMs, IsHeading = true });
                    }

                    break;
                case MarkdownBlockKind.Paragraph:
                    AddText(sentences, string.Join('\n', Lines(block)), ParagraphPauseMs);
                    break;
                case MarkdownBlockKind.Quote:
                    AddText(sentences, block.Text, ParagraphPauseMs);
                    break;
                case MarkdownBlockKind.ListItem:
                    AddText(sentences, block.Text, ListItemPauseMs);
                    break;
                case MarkdownBlockKind.Table:
                    AddTable(sentences, block);
                    break;
                case MarkdownBlockKind.CodeBlock:
                    sentences.Add(new ReadAloudSentenceDto { Text = CodeBlockText, PauseAfterMs = ParagraphPauseMs });
                    break;
                case MarkdownBlockKind.Rule:
                    AddPause(sentences, HeadingPauseMs);
                    break;
            }
        }

        foreach (var sentence in sentences)
        {
            var spoken = SpeechNormalizer.Normalize(sentence.Text, abbreviations);
            sentence.Spoken = spoken.Length > 0 ? spoken : sentence.Text;
        }

        return sentences;
    }

    /// <summary>
    /// Hvor oplæsningen starter, når den skal starte ved en overskrift: først en overskrift med præcis den tekst, ellers den første, der
    /// indeholder teksten (uden forskel på store og små bogstaver). -1, når ingen overskrift passer.
    /// </summary>
    public static int IndexOfHeading(IReadOnlyList<ReadAloudSentenceDto> sentences, string heading)
    {
        var wanted = Normalize(heading);
        if (wanted.Length == 0)
        {
            return -1;
        }

        for (var i = 0; i < sentences.Count; i++)
        {
            if (sentences[i].IsHeading && Normalize(sentences[i].Text) == wanted)
            {
                return i;
            }
        }

        for (var i = 0; i < sentences.Count; i++)
        {
            if (sentences[i].IsHeading && Normalize(sentences[i].Text).Contains(wanted, StringComparison.Ordinal))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Overskrifterne i dokumentet, så en fejlbesked kan nævne dem.</summary>
    public static List<string> Headings(IReadOnlyList<ReadAloudSentenceDto> sentences) =>
        [.. sentences.Where(x => x.IsHeading).Select(x => x.Text)];

    /// <summary>Et afsnits linjer. Et hårdt linjeskift deler sætningen, ellers hænger linjerne sammen.</summary>
    private static IEnumerable<string> Lines(MarkdownBlock block)
    {
        var current = string.Empty;
        foreach (var line in block.Lines)
        {
            current = current.Length == 0 ? line.Text : current + " " + line.Text;
            if (line.HardBreak)
            {
                yield return current;
                current = string.Empty;
            }
        }

        if (current.Length > 0)
        {
            yield return current;
        }
    }

    private static void AddText(List<ReadAloudSentenceDto> sentences, string markdown, int pauseAfterMs)
    {
        var splitter = new SpeechSentenceSplitter();
        var added = false;
        foreach (var sentence in splitter.Add(markdown).Concat(splitter.Flush()))
        {
            var spoken = SpeechText.FromMarkdown(sentence);
            if (spoken.Length > 0)
            {
                sentences.Add(new ReadAloudSentenceDto { Text = spoken });
                added = true;
            }
        }

        if (added)
        {
            AddPause(sentences, pauseAfterMs);
        }
    }

    /// <summary>En tabel læses række for række som "kolonne: værdi, kolonne: værdi". Tomme celler springes over.</summary>
    private static void AddTable(List<ReadAloudSentenceDto> sentences, MarkdownBlock table)
    {
        var header = table.Header.Select(SpeechText.FromMarkdown).ToList();
        var rows = 0;
        foreach (var row in table.Rows)
        {
            var pairs = new List<string>();
            for (var column = 0; column < row.Count; column++)
            {
                var value = SpeechText.FromMarkdown(row[column]);
                if (value.Length == 0)
                {
                    continue;
                }

                var name = column < header.Count ? header[column] : string.Empty;
                pairs.Add(name.Length > 0 ? $"{name}: {value}" : value);
            }

            if (pairs.Count > 0)
            {
                var text = string.Join(", ", pairs);
                sentences.Add(new ReadAloudSentenceDto { Text = ".!?".Contains(text[^1]) ? text : text + "." });
                rows++;
            }
        }

        if (rows > 0)
        {
            AddPause(sentences, ParagraphPauseMs);
        }
    }

    /// <summary>Forlænger pausen efter den sidste sætning (pauser lægges ikke sammen).</summary>
    private static void AddPause(List<ReadAloudSentenceDto> sentences, int pauseMs)
    {
        if (sentences.Count > 0)
        {
            sentences[^1].PauseAfterMs = Math.Max(sentences[^1].PauseAfterMs, pauseMs);
        }
    }

    private static string Normalize(string text) =>
        string.Join(' ', SpeechText.FromMarkdown(text).ToLowerInvariant()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)).Trim('.', ':', '!', '?', ' ');
}
