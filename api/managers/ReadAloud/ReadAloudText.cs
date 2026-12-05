using System.Text.RegularExpressions;
using api.Extensions;
using api.Managers.Conversations;
using api.Managers.ReadAloud.Dtos;

namespace api.Managers.ReadAloud;

/// <summary>
/// Et Markdown-dokument som sætninger og dele til oplæsning (step 56 og 59). Ren hjælper ovenpå <see cref="MarkdownReader"/>: overskrifter læses
/// som en sætning med en pause efter, punkter i lister og afsnit deles i sætninger, en kodeblok nævnes kun, og et link læses som sin tekst. En
/// tabel læses med en fast teknik: at der er en tabel, hvad den handler om, og hvor mange rækker den har, så kolonnerne, så én række ad gangen
/// med kolonnernes navne, og til sidst at tabellen er slut. Det, der kun er til at se på (fremhævning, adresser, kildehenvisninger, fodnoter og
/// emojis), fjernes. Hver sætning får også det, stemmen siger (<see cref="SpeechNormalizer"/>, step 57): forkortelser skrevet ud, tal som ord
/// og tegn som pauser.
/// Dokumentets dele (step 59): afsnit fra overskrift til overskrift, indholdsfortegnelsen, tabellerne, kildelisten og noterne og bilagene. Hver
/// sætning ved, hvilken del den hører til, og hver del ved, hvor den slutter, så den kan springes over.
/// </summary>
public static partial class ReadAloudText
{
    /// <summary>Pausen efter en overskrift og efter en tabel.</summary>
    public const int HeadingPauseMs = 700;

    /// <summary>Pausen efter et afsnit og en kodeblok.</summary>
    public const int ParagraphPauseMs = 350;

    /// <summary>Pausen efter et punkt i en liste, en linje i en indholdsfortegnelse og en række i en tabel.</summary>
    public const int ListItemPauseMs = 200;

    /// <summary>Det, der siges i stedet for en kodeblok.</summary>
    public const string CodeBlockText = "Her er en kodeblok, som springes over.";

    /// <summary>Det, der siges efter den sidste række i en tabel.</summary>
    public const string TableEndText = "Tabellen er slut.";

    /// <summary>Titlen på delen med fodnoterne, når de ikke står under en overskrift som "Noter".</summary>
    public const string FootnotesTitle = "Fodnoter";

    /// <summary>Så mange ord må en billedtekst uden kolon og en fed linje højst have for at være en tabels titel.</summary>
    public const int MaxTitleWords = 12;

    /// <summary>Så mange linjer i træk skal ligne en indholdsfortegnelse, før de regnes som en (uden en overskrift som "Indholdsfortegnelse").</summary>
    public const int MinTableOfContentsLines = 3;

    private static readonly HashSet<string> TableOfContentsTitles =
        ["indholdsfortegnelse", "indhold", "indholdsoversigt", "contents", "table of contents"];

    private static readonly HashSet<string> ReferenceWords =
    [
        "kilder", "kildeliste", "kildefortegnelse", "litteratur", "litteraturliste", "referencer", "referenceliste", "bibliografi",
        "noter", "fodnoter", "slutnoter", "references", "bibliography", "sources", "notes", "footnotes", "endnotes"
    ];

    private static readonly HashSet<string> ReferenceJoins = ["og", "and", "&"];

    /// <summary>
    /// Dokumentets sætninger i rækkefølge. Tom, når der intet er at læse op. <paramref name="abbreviations"/> er forkortelserne, der skrives
    /// ud (standard: de indbyggede).
    /// </summary>
    public static List<ReadAloudSentenceDto> Sentences(string markdown, SpeechAbbreviationMatcher? abbreviations = null) =>
        Read(markdown, abbreviations).Sentences;

    /// <summary>Dokumentets sætninger og dele (step 59). Begge er tomme, når der intet er at læse op.</summary>
    public static ReadAloudContentDto Read(string markdown, SpeechAbbreviationMatcher? abbreviations = null)
    {
        var content = new Builder(MarkdownReader.Read(markdown)).Build();
        foreach (var sentence in content.Sentences)
        {
            var spoken = SpeechNormalizer.Normalize(sentence.Text, abbreviations);
            sentence.Spoken = spoken.Length > 0 ? spoken : sentence.Text;
        }

        return content;
    }

    /// <summary>
    /// Dokumentet fra sætningen <paramref name="start"/> (fx en overskrift): sætningerne derfra og de dele, der har sætninger derfra, med
    /// indeksene regnet om. En del, der begyndte før, begynder nu ved den første sætning.
    /// </summary>
    public static ReadAloudContentDto From(ReadAloudContentDto content, int start)
    {
        if (start <= 0)
        {
            return content;
        }

        var map = new Dictionary<int, int>();
        var parts = new List<ReadAloudPartDto>();
        for (var i = 0; i < content.Parts.Count; i++)
        {
            var part = content.Parts[i];
            if (part.LastSentence < start)
            {
                continue;
            }

            map[i] = parts.Count;
            parts.Add(new ReadAloudPartDto
            {
                Kind = part.Kind,
                Title = part.Title,
                FirstSentence = Math.Max(0, part.FirstSentence - start),
                LastSentence = part.LastSentence - start,
                Count = part.Count,
                // En del, der har sætninger fra start, ligger i en del, der også har det.
                Parent = part.Parent is { } parent && map.TryGetValue(parent, out var newParent) ? newParent : null
            });
        }

        return new ReadAloudContentDto
        {
            Parts = parts,
            Sentences = [.. content.Sentences.Skip(start).Select(x => new ReadAloudSentenceDto
            {
                Text = x.Text,
                Spoken = x.Spoken,
                PauseAfterMs = x.PauseAfterMs,
                IsHeading = x.IsHeading,
                Part = map[x.Part]
            })]
        };
    }

    /// <summary>
    /// Dokumentet uden de dele, <paramref name="skip"/> siger ja til (step 60). Hver del, der springes over, bliver én kort sætning, der siger
    /// det ("En tabel vedrørende Budget springes over."), så brugeren ved, hvor oplæsningen er. Dele inde i den forsvinder, og ligger en del,
    /// der springes over, inde i en anden, der også springes over, nævnes kun den yderste. En del, der springes over, beholder sit antal,
    /// og dens første og sidste sætning er sætningen, der siger det. Indeksene regnes om.
    /// </summary>
    public static ReadAloudContentDto Skip(ReadAloudContentDto content, Func<ReadAloudPartDto, bool> skip, SpeechAbbreviationMatcher? abbreviations = null)
    {
        var parts = content.Parts;

        // Den yderste del, der springes over, for hver del, eller -1. En del ligger altid efter den, den ligger i.
        var root = new int[parts.Count];
        for (var p = 0; p < parts.Count; p++)
        {
            var outer = parts[p].Parent is { } parent && parent < p ? root[parent] : -1;
            root[p] = outer >= 0 ? outer : skip(parts[p]) ? p : -1;
        }

        if (root.All(x => x < 0))
        {
            return content;
        }

        var sentences = new List<ReadAloudSentenceDto>();
        var noticed = new HashSet<int>();
        foreach (var sentence in content.Sentences)
        {
            var skipped = root[sentence.Part];
            if (skipped < 0)
            {
                sentences.Add(Copy(sentence, sentence.Part));
                continue;
            }

            if (noticed.Add(skipped))
            {
                var text = SkipNotice(parts[skipped]);
                var spoken = SpeechNormalizer.Normalize(text, abbreviations);
                sentences.Add(new ReadAloudSentenceDto
                {
                    Text = text,
                    Spoken = spoken.Length > 0 ? spoken : text,
                    PauseAfterMs = ParagraphPauseMs,
                    Part = skipped
                });
            }
        }

        // Delene inde i en del, der springes over, forsvinder. De andre får deres første og sidste sætning regnet igen.
        var first = new int[parts.Count];
        var last = new int[parts.Count];
        Array.Fill(first, -1);
        for (var i = 0; i < sentences.Count; i++)
        {
            for (int? part = sentences[i].Part; part is { } p; part = parts[p].Parent)
            {
                if (first[p] < 0)
                {
                    first[p] = i;
                }

                last[p] = i;
            }
        }

        var map = new Dictionary<int, int>();
        var kept = new List<ReadAloudPartDto>();
        for (var p = 0; p < parts.Count; p++)
        {
            if (first[p] < 0 || (root[p] >= 0 && root[p] != p))
            {
                continue;
            }

            var part = parts[p];
            map[p] = kept.Count;
            kept.Add(new ReadAloudPartDto
            {
                Kind = part.Kind,
                Title = part.Title,
                FirstSentence = first[p],
                LastSentence = last[p],
                Count = root[p] == p || part.Kind is not (ReadAloudPartKind.Section or ReadAloudPartKind.Appendix) ? part.Count : last[p] - first[p] + 1,
                Parent = part.Parent is { } parent && map.TryGetValue(parent, out var newParent) ? newParent : null
            });
        }

        foreach (var sentence in sentences)
        {
            sentence.Part = map[sentence.Part];
        }

        return new ReadAloudContentDto { Sentences = sentences, Parts = kept };
    }

    /// <summary>Sætningen, der siger, at en del springes over.</summary>
    public static string SkipNotice(ReadAloudPartDto part) => part.Kind switch
    {
        ReadAloudPartKind.TableOfContents => "Indholdsfortegnelsen springes over.",
        ReadAloudPartKind.Table => part.Title.Length > 0 ? $"En tabel vedrørende {part.Title} springes over." : "En tabel springes over.",
        ReadAloudPartKind.References when part.Title == FootnotesTitle => "Fodnoterne springes over.",
        ReadAloudPartKind.References => part.Title.Length > 0 ? $"Afsnittet {part.Title} springes over." : "Kildelisten springes over.",
        ReadAloudPartKind.Appendix => part.Title.Length > 0 ? $"{char.ToUpperInvariant(part.Title[0])}{part.Title[1..]} springes over." : "Bilaget springes over.",
        _ => part.Title.Length > 0 ? $"Afsnittet {part.Title} springes over." : "Et afsnit springes over."
    };

    private static ReadAloudSentenceDto Copy(ReadAloudSentenceDto sentence, int part) => new()
    {
        Text = sentence.Text,
        Spoken = sentence.Spoken,
        PauseAfterMs = sentence.PauseAfterMs,
        IsHeading = sentence.IsHeading,
        Part = part
    };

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

    /// <summary>Slags del, en overskrift begynder: en indholdsfortegnelse, en kildeliste, et bilag eller et almindeligt afsnit.</summary>
    public static ReadAloudPartKind KindOfHeading(string heading)
    {
        var text = HeadingNumber().Replace(SpeechText.FromMarkdown(heading).ToLowerInvariant(), string.Empty).Trim().TrimEnd(':', '.').Trim();
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0)
        {
            return ReadAloudPartKind.Section;
        }

        if (TableOfContentsTitles.Contains(string.Join(' ', words)))
        {
            return ReadAloudPartKind.TableOfContents;
        }

        if (AppendixHeading().IsMatch(text))
        {
            return ReadAloudPartKind.Appendix;
        }

        var meaningful = words.Where(x => !ReferenceJoins.Contains(x)).ToList();
        return meaningful.Count > 0 && meaningful.All(ReferenceWords.Contains) ? ReadAloudPartKind.References : ReadAloudPartKind.Section;
    }

    /// <summary>Bygger sætningerne og delene i én gennemgang af blokkene.</summary>
    private sealed class Builder(List<MarkdownBlock> blocks)
    {
        private readonly List<ReadAloudSentenceDto> _sentences = [];
        private readonly List<ReadAloudPartDto> _parts = [];

        /// <summary>Blokke, der er brugt som en tabels titel (en billedtekst eller en fed linje) og ikke læses op en gang til.</summary>
        private readonly HashSet<int> _usedAsTitle = [];

        private readonly Dictionary<int, string> _tableTitles = [];

        /// <summary>Det afsnit eller den del under en overskrift (fx Kilder), sætningerne hører til nu. Null før første sætning.</summary>
        private int? _section;

        /// <summary>Den del under en overskrift, der ikke er et almindeligt afsnit (fx et bilag), og blokken, hvor den slutter.</summary>
        private ReadAloudPartKind? _regionKind;
        private int _regionEnd = -1;

        /// <summary>Delen "Fodnoter" og blokken med de sidste fodnoter, så fodnoter med tomme linjer imellem bliver én del.</summary>
        private int _footnotesPart = -1;
        private int _footnotesBlock = -2;

        public ReadAloudContentDto Build()
        {
            FindTableTitles();
            for (var i = 0; i < blocks.Count; i++)
            {
                if (_regionKind is not null && i >= _regionEnd)
                {
                    _regionKind = null;
                    _section = null;
                }

                if (_usedAsTitle.Contains(i))
                {
                    continue;
                }

                var block = blocks[i];
                switch (block.Kind)
                {
                    case MarkdownBlockKind.Heading:
                        AddHeading(i, block);
                        break;
                    case MarkdownBlockKind.Paragraph when _regionKind == ReadAloudPartKind.TableOfContents:
                        foreach (var line in block.Lines)
                        {
                            AddTableOfContentsEntry(line.Text);
                        }

                        break;
                    case MarkdownBlockKind.Paragraph when Footnote().IsMatch(block.Lines[0].Text):
                        AddFootnotes(i, block);
                        break;
                    case MarkdownBlockKind.ListItem when _regionKind == ReadAloudPartKind.TableOfContents:
                        AddTableOfContentsEntry(block.Text);
                        break;
                    case MarkdownBlockKind.Paragraph or MarkdownBlockKind.ListItem when _regionKind is null && TableOfContentsRun(i) is { } end:
                        AddTableOfContents(i, end);
                        i = end - 1;
                        break;
                    case MarkdownBlockKind.Paragraph:
                        AddEntry(AddText(string.Join('\n', Lines(block)), ParagraphPauseMs, Section()));
                        break;
                    case MarkdownBlockKind.Quote:
                        AddEntry(AddText(block.Text, ParagraphPauseMs, Section()));
                        break;
                    case MarkdownBlockKind.ListItem:
                        AddEntry(AddText(block.Text, ListItemPauseMs, Section()));
                        break;
                    case MarkdownBlockKind.Table:
                        AddTable(i, block);
                        break;
                    case MarkdownBlockKind.CodeBlock:
                        Add(CodeBlockText, ParagraphPauseMs, Section());
                        break;
                    case MarkdownBlockKind.Rule:
                        AddPause(HeadingPauseMs);
                        break;
                }
            }

            return Finish();
        }

        /// <summary>
        /// En overskrift begynder et nyt afsnit, eller en indholdsfortegnelse, en kildeliste eller et bilag, der varer til næste overskrift på
        /// samme eller et højere niveau. Overskrifter inde i sådan en del hører til den.
        /// </summary>
        private void AddHeading(int index, MarkdownBlock block)
        {
            var heading = SpeechText.FromMarkdown(Clean(block.Text));
            if (_regionKind is null)
            {
                var kind = KindOfHeading(heading);
                _section = NewPart(kind, heading, null);
                if (kind != ReadAloudPartKind.Section)
                {
                    _regionKind = kind;
                    _regionEnd = EndOfRegion(index, block.Level);
                }
            }

            if (heading.Length > 0)
            {
                // Lige efter en overskrift kommer en pause. En overskrift lige efter et afsnit får også pausen før sig.
                AddPause(ParagraphPauseMs);
                _sentences.Add(new ReadAloudSentenceDto { Text = heading, PauseAfterMs = HeadingPauseMs, IsHeading = true, Part = _section!.Value });
            }
        }

        private int EndOfRegion(int heading, int level)
        {
            var end = heading + 1;
            while (end < blocks.Count && !(blocks[end].Kind == MarkdownBlockKind.Heading && blocks[end].Level <= level))
            {
                end++;
            }

            return end;
        }

        /// <summary>
        /// En tabel: "Der er en tabel vedrørende Budget med 3 rækker.", "Kolonnerne er Post, Beløb og Note.", "Række 1: Post: Løn, Beløb: …"
        /// og "Tabellen er slut.". Tomme celler og tomme rækker springes over, og kolonnerne nævnes kun, når de har navne.
        /// </summary>
        private void AddTable(int index, MarkdownBlock table)
        {
            var header = table.Header.Select(Cell).ToList();
            var names = header.Where(x => x.Length > 0).ToList();
            var rows = new List<string>();
            foreach (var row in table.Rows)
            {
                var pairs = new List<string>();
                for (var column = 0; column < row.Count; column++)
                {
                    var value = Cell(row[column]);
                    if (value.Length == 0)
                    {
                        continue;
                    }

                    var name = column < header.Count ? header[column] : string.Empty;
                    pairs.Add(name.Length > 0 ? $"{name}: {value}" : value);
                }

                if (pairs.Count > 0)
                {
                    rows.Add(string.Join(", ", pairs));
                }
            }

            if (rows.Count == 0 && names.Count == 0)
            {
                return;
            }

            var title = _tableTitles.GetValueOrDefault(index, string.Empty);
            var part = NewPart(ReadAloudPartKind.Table, title, Section());
            _parts[part].Count = rows.Count;
            var size = rows.Count switch
            {
                0 => "uden rækker",
                1 => "med én række",
                _ => $"med {rows.Count} rækker"
            };
            Add(title.Length > 0 ? $"Der er en tabel vedrørende {title} {size}." : $"Der er en tabel {size}.", ListItemPauseMs, part);
            if (names.Count > 0)
            {
                Add(names.Count == 1 ? $"Kolonnen er {names[0]}." : $"Kolonnerne er {Join(names)}.", ListItemPauseMs, part);
            }

            for (var row = 0; row < rows.Count; row++)
            {
                Add(WithPeriod($"Række {row + 1}: {rows[row]}"), ListItemPauseMs, part);
            }

            Add(TableEndText, HeadingPauseMs, part);
        }

        /// <summary>
        /// Tabellernes titler: en billedtekst ("Tabel 1: Budget") lige før eller lige efter tabellen, en linje med kun fed tekst lige før, og
        /// ellers overskriften lige før. Står billedteksterne før den første tabel med en, bruges kun billedtekster før, og omvendt, så en
        /// billedtekst mellem to tabeller hører til den rigtige.
        /// </summary>
        private void FindTableTitles()
        {
            bool? captionsBefore = null;
            for (var i = 0; i < blocks.Count; i++)
            {
                if (blocks[i].Kind != MarkdownBlockKind.Table)
                {
                    continue;
                }

                var before = i > 0 && !_usedAsTitle.Contains(i - 1) ? Caption(blocks[i - 1]) : null;
                var after = i + 1 < blocks.Count ? Caption(blocks[i + 1]) : null;
                captionsBefore ??= before is not null ? true : after is not null ? false : null;

                if (before is not null && captionsBefore == true)
                {
                    _usedAsTitle.Add(i - 1);
                    _tableTitles[i] = before;
                }
                else if (after is not null && captionsBefore == false)
                {
                    _usedAsTitle.Add(i + 1);
                    _tableTitles[i] = after;
                }
                else if (i > 0 && !_usedAsTitle.Contains(i - 1) && BoldLine(blocks[i - 1]) is { } bold)
                {
                    _usedAsTitle.Add(i - 1);
                    _tableTitles[i] = bold;
                }
                else if (i > 0 && blocks[i - 1].Kind == MarkdownBlockKind.Heading)
                {
                    _tableTitles[i] = Title(blocks[i - 1].Text);
                }
            }
        }

        /// <summary>Hvor en række linjer, der ligner en indholdsfortegnelse, slutter (blokken efter), eller null, når der er færre end tre.</summary>
        private int? TableOfContentsRun(int start)
        {
            var lines = 0;
            var end = start;
            for (; end < blocks.Count; end++)
            {
                var block = blocks[end];
                if (block.Kind == MarkdownBlockKind.ListItem && TableOfContentsLine().IsMatch(block.Text))
                {
                    lines++;
                }
                else if (block.Kind == MarkdownBlockKind.Paragraph && !_usedAsTitle.Contains(end) &&
                         block.Lines.All(x => TableOfContentsLine().IsMatch(x.Text)))
                {
                    lines += block.Lines.Count;
                }
                else
                {
                    break;
                }
            }

            return lines >= MinTableOfContentsLines ? end : null;
        }

        private void AddTableOfContents(int start, int end)
        {
            var part = NewPart(ReadAloudPartKind.TableOfContents, string.Empty, Section());
            for (var i = start; i < end; i++)
            {
                if (blocks[i].Kind == MarkdownBlockKind.ListItem)
                {
                    AddTableOfContentsEntry(blocks[i].Text, part);
                }
                else
                {
                    foreach (var line in blocks[i].Lines)
                    {
                        AddTableOfContentsEntry(line.Text, part);
                    }
                }
            }
        }

        /// <summary>En linje i en indholdsfortegnelse uden prikkerne: "Indledning, side 3." eller bare "Indledning.".</summary>
        private void AddTableOfContentsEntry(string markdown, int? part = null)
        {
            var match = PageNumber().Match(markdown);
            var title = Title(match.Success ? match.Groups["title"].Value : markdown);
            if (title.Length == 0)
            {
                return;
            }

            Add(match.Success ? $"{title}, side {match.Groups["page"].Value}." : WithPeriod(title), ListItemPauseMs, part ?? Section());
            _parts[part ?? Section()].Count++;
        }

        /// <summary>Fodnoter ([^1]: …) læses som "Fodnote 1: …". Uden for en kildeliste bliver de deres egen del, "Fodnoter".</summary>
        private void AddFootnotes(int index, MarkdownBlock block)
        {
            var part = _regionKind == ReadAloudPartKind.References ? Section()
                : _footnotesBlock == index - 1 ? _footnotesPart
                : NewPart(ReadAloudPartKind.References, FootnotesTitle, Section());
            _footnotesPart = part;
            _footnotesBlock = index;
            var notes = new List<(string Id, string Text)>();
            foreach (var line in block.Lines)
            {
                if (Footnote().Match(line.Text) is { Success: true } note)
                {
                    notes.Add((note.Groups["id"].Value, note.Groups["text"].Value));
                }
                else if (notes.Count > 0)
                {
                    notes[^1] = (notes[^1].Id, notes[^1].Text + " " + line.Text);
                }
            }

            foreach (var (id, text) in notes)
            {
                if (AddText($"Fodnote {id}: {text}", ListItemPauseMs, part))
                {
                    _parts[part].Count++;
                }
            }
        }

        /// <summary>En post i en kildeliste tælles med i dens antal.</summary>
        private void AddEntry(bool added)
        {
            if (added && _regionKind == ReadAloudPartKind.References)
            {
                _parts[Section()].Count++;
            }
        }

        private bool AddText(string markdown, int pauseAfterMs, int part)
        {
            var splitter = new SpeechSentenceSplitter();
            var added = false;
            foreach (var sentence in splitter.Add(Clean(markdown)).Concat(splitter.Flush()))
            {
                var spoken = SpeechText.FromMarkdown(sentence);
                if (spoken.Length > 0)
                {
                    _sentences.Add(new ReadAloudSentenceDto { Text = spoken, Part = part });
                    added = true;
                }
            }

            if (added)
            {
                AddPause(pauseAfterMs);
            }

            return added;
        }

        private void Add(string text, int pauseAfterMs, int part) =>
            _sentences.Add(new ReadAloudSentenceDto { Text = text, PauseAfterMs = pauseAfterMs, Part = part });

        /// <summary>Forlænger pausen efter den sidste sætning (pauser lægges ikke sammen).</summary>
        private void AddPause(int pauseMs)
        {
            if (_sentences.Count > 0)
            {
                _sentences[^1].PauseAfterMs = Math.Max(_sentences[^1].PauseAfterMs, pauseMs);
            }
        }

        /// <summary>Det afsnit, sætningerne hører til nu. Teksten før den første overskrift er et afsnit uden titel.</summary>
        private int Section() => _section ??= NewPart(ReadAloudPartKind.Section, string.Empty, null);

        private int NewPart(ReadAloudPartKind kind, string title, int? parent)
        {
            _parts.Add(new ReadAloudPartDto { Kind = kind, Title = title, Parent = parent });
            return _parts.Count - 1;
        }

        /// <summary>Delenes første og sidste sætning (også de sætninger, der ligger i en del inde i dem), og dele uden sætninger fjernes.</summary>
        private ReadAloudContentDto Finish()
        {
            var first = new int[_parts.Count];
            var last = new int[_parts.Count];
            Array.Fill(first, -1);
            for (var i = 0; i < _sentences.Count; i++)
            {
                for (int? part = _sentences[i].Part; part is { } p; part = _parts[p].Parent)
                {
                    if (first[p] < 0)
                    {
                        first[p] = i;
                    }

                    last[p] = i;
                }
            }

            var map = new Dictionary<int, int>();
            var parts = new List<ReadAloudPartDto>();
            for (var p = 0; p < _parts.Count; p++)
            {
                if (first[p] < 0)
                {
                    continue;
                }

                var part = _parts[p];
                map[p] = parts.Count;
                part.FirstSentence = first[p];
                part.LastSentence = last[p];
                part.Parent = part.Parent is { } parent ? map[parent] : null;
                if (part.Kind is ReadAloudPartKind.Section or ReadAloudPartKind.Appendix)
                {
                    part.Count = last[p] - first[p] + 1;
                }

                parts.Add(part);
            }

            foreach (var sentence in _sentences)
            {
                sentence.Part = map[sentence.Part];
            }

            return new ReadAloudContentDto { Sentences = _sentences, Parts = parts };
        }
    }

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

    /// <summary>En billedtekst til en tabel ("Tabel 1: Budget" eller "*Tabel 2 – Udgifter*"): titlen uden "Tabel 1", eller tom.</summary>
    private static string? Caption(MarkdownBlock block)
    {
        if (block.Kind != MarkdownBlockKind.Paragraph || block.Lines.Count != 1)
        {
            return null;
        }

        var text = MarkdownReader.PlainText(block.Lines[0].Text).Trim();
        if (text.Length > 200)
        {
            return null;
        }

        if (TableCaption().Match(text) is { Success: true } caption)
        {
            return Title(caption.Groups["title"].Value);
        }

        // Uden kolon eller streg ("Tabel 1 Budget for 2026") kun en kort titel, så "Tabel 1 viser, at …" læses som tekst.
        var bare = TableCaptionWithoutSeparator().Match(text);
        return bare.Success && WordCount(bare.Groups["title"].Value) <= MaxTitleWords ? Title(bare.Groups["title"].Value) : null;
    }

    /// <summary>En linje med kun fed tekst ("**Budget 2026**") som en tabels titel, eller null.</summary>
    private static string? BoldLine(MarkdownBlock block)
    {
        if (block.Kind != MarkdownBlockKind.Paragraph || block.Lines.Count != 1)
        {
            return null;
        }

        var match = Bold().Match(block.Lines[0].Text.Trim());
        var title = match.Success ? Title(match.Groups["text"].Value) : string.Empty;
        return title.Length > 0 && WordCount(title) <= MaxTitleWords ? title : null;
    }

    /// <summary>En titel uden Markdown, fodnoter og punktum eller kolon til sidst.</summary>
    private static string Title(string markdown) => SpeechText.FromMarkdown(Clean(markdown)).TrimEnd('.', ':', ' ');

    private static string Cell(string markdown) => SpeechText.FromMarkdown(Clean(markdown));

    /// <summary>Teksten uden henvisninger til fodnoter ([^1]).</summary>
    private static string Clean(string markdown) => FootnoteReference().Replace(markdown, string.Empty);

    private static int WordCount(string text) => text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;

    private static string WithPeriod(string text) => ".!?".Contains(text[^1]) ? text : text + ".";

    /// <summary>"A", "A og B" og "A, B og C".</summary>
    private static string Join(IReadOnlyList<string> items) =>
        items.Count == 1 ? items[0] : string.Join(", ", items.Take(items.Count - 1)) + " og " + items[^1];

    private static string Normalize(string text) =>
        string.Join(' ', SpeechText.FromMarkdown(text).ToLowerInvariant()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)).Trim('.', ':', '!', '?', ' ');

    /// <summary>Et nummer foran en overskrift: "3.", "3.2", "A." eller "IV.".</summary>
    [GeneratedRegex(@"^(?:\d+(?:\.\d+)*\.?|[a-z]\.|[ivx]+\.)\s+")]
    private static partial Regex HeadingNumber();

    [GeneratedRegex(@"^(?:bilag|appendiks|appendix)\b")]
    private static partial Regex AppendixHeading();

    /// <summary>"Tabel 1: Budget", "Tabel 2.1 – Udgifter", "Table 3. Costs" eller "Tabel: Budget".</summary>
    [GeneratedRegex(@"^(?:tabel|table)\s*(?:\d+(?:\.\d+)*[a-z]?)?\s*(?:[:\-–—]|\.(?!\d))\s*(?<title>.*)$", RegexOptions.IgnoreCase)]
    private static partial Regex TableCaption();

    /// <summary>"Tabel 1 Budget for 2026": en billedtekst uden kolon eller streg, som ikke slutter som en sætning.</summary>
    [GeneratedRegex(@"^(?:tabel|table)\s+\d+(?:\.\d+)*[a-z]?\s+(?<title>.*[^.!?\s])$", RegexOptions.IgnoreCase)]
    private static partial Regex TableCaptionWithoutSeparator();

    [GeneratedRegex(@"^(?:\*\*(?<text>[^*]+)\*\*|__(?<text>[^_]+)__):?$")]
    private static partial Regex Bold();

    /// <summary>En linje i en indholdsfortegnelse: et link til et afsnit i dokumentet, eller en tekst med prikker (eller tabulator) og et sidetal til sidst.</summary>
    [GeneratedRegex(@"^\s*(?:(?:\d+(?:\.\d+)*\.?\s+)?\[[^\]]+\]\(#[^)\s]*\)(?:\s*(?:(?:\.\s?){2,}|…+|(?:·\s?){2,})?\s*\d{1,4})?|.*\S\s*(?:(?:\.\s?){3,}|…+|(?:·\s?){3,}|\t+)\s*\d{1,4})\s*$")]
    private static partial Regex TableOfContentsLine();

    /// <summary>
    /// Prikkerne og sidetallet til sidst i en linje i en indholdsfortegnelse: "Indledning ..... 3", "Indledning … 3", "Indledning\t3" og
    /// "[Indledning](#indledning) 3". Et tal efter et mellemrum alene er en del af titlen ("Kapitel 3"), medmindre titlen er et link.
    /// </summary>
    [GeneratedRegex(@"^(?<title>.*?\S)\s*(?:(?:\.\s?){2,}|…+|(?:·\s?){2,}|\t+)\s*(?<page>\d{1,4})\s*$|^(?<title>.*\))\s+(?<page>\d{1,4})\s*$")]
    private static partial Regex PageNumber();

    /// <summary>En fodnote: "[^1]: Danmarks Statistik, 2025."</summary>
    [GeneratedRegex(@"^\[\^(?<id>[^\]\s]+)\]:\s*(?<text>.*)$")]
    private static partial Regex Footnote();

    /// <summary>En henvisning til en fodnote i teksten: "[^1]" (ikke selve fodnoten "[^1]:").</summary>
    [GeneratedRegex(@"\[\^[^\]\s]+\](?!:)")]
    private static partial Regex FootnoteReference();
}
