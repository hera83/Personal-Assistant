using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Piece = api.Extensions.MarkdownText.Piece;

namespace api.Extensions;

/// <summary>
/// En HTML-fil som Markdown (step 53), læst med AngleSharp. Overskrifter (h1-h6), afsnit, lister i flere niveauer (også nummererede med start),
/// tabeller (første række som overskrift, colspan), citater, kodeblokke (pre, med sproget fra klassen language-xxx), vandrette streger, fed, kursiv,
/// overstreget, kode, links (kun http, https, mailto og tel) og linjeskift. Siden bliver aldrig kørt: script, style, noscript, skabeloner, iframes,
/// skjulte dele og menuer (nav) kommer ikke med, og billeder står som en advarsel. Har siden hverken h1 eller en titel i brødteksten, bliver
/// titlen i head til en overskrift. Ren hjælper.
/// </summary>
public static partial class HtmlMarkdownConverter
{
    private static readonly HashSet<string> Skipped = new(StringComparer.Ordinal)
    {
        "script", "style", "noscript", "template", "head", "iframe", "object", "embed", "svg", "canvas", "audio", "video", "map", "select",
        "datalist", "input", "dialog", "link", "meta", "base", "param", "source", "track", "math"
    };

    private static readonly HashSet<string> Blocks = new(StringComparer.Ordinal)
    {
        "address", "article", "aside", "blockquote", "body", "caption", "center", "dd", "details", "div", "dl", "dt", "fieldset", "figcaption",
        "figure", "footer", "form", "h1", "h2", "h3", "h4", "h5", "h6", "header", "hgroup", "hr", "html", "legend", "li", "main", "nav", "ol", "p",
        "pre", "section", "summary", "table", "tbody", "td", "tfoot", "th", "thead", "tr", "ul"
    };

    private static readonly HashSet<string> Pages = new(StringComparer.Ordinal) { "nav" };

    private static readonly HashSet<string> PageParts = new(StringComparer.Ordinal) { "aside", "footer", "header" };

    private static readonly string[] AllowedSchemes = ["http", "https", "mailto", "tel"];

    public static MarkdownConversionResult ToMarkdown(Stream stream, int maxChars = int.MaxValue) =>
        ToMarkdown(MarkdownText.ReadText(stream), maxChars);

    public static MarkdownConversionResult ToMarkdown(string html, int maxChars = int.MaxValue)
    {
        var document = new HtmlParser().ParseDocument(html);
        return new Converter(maxChars, document.QuerySelector("main, article") is not null).Run(document);
    }

    private sealed record Format(bool Bold = false, bool Italic = false, bool Strike = false, bool Code = false, string? Url = null);

    private sealed record Block(string Text, bool IsList = false);

    private sealed class Converter(int maxChars, bool hasMainContent)
    {
        private int _images;

        public MarkdownConversionResult Run(IDocument document)
        {
            var writer = new MarkdownText.Writer(maxChars);
            var body = document.Body ?? (IElement?)document.DocumentElement;
            if (body is null)
            {
                return writer.Finish();
            }

            var blocks = Convert(body, new Format(), lineStart: true);
            var title = document.Title?.Trim() ?? string.Empty;
            if (title.Length > 0 && blocks.Count > 0 && !blocks.Any(x => x.Text.StartsWith("# ", StringComparison.Ordinal)))
            {
                writer.Block(MarkdownText.Heading(1, MarkdownText.Text(title)));
            }

            foreach (var block in blocks)
            {
                if (writer.IsFull)
                {
                    break;
                }

                writer.Block(block.Text);
            }

            return writer.Finish(_images > 0 ? [$"{MarkdownText.Count(_images, "billede", "billeder")} blev ikke med."] : []);
        }

        /// <summary>Blokkene i et element: tekst og inline-elementer samles til afsnit, og hvert blok-element giver sine egne blokke.</summary>
        private List<Block> Convert(INode parent, Format format, bool lineStart)
        {
            var result = new List<Block>();
            var inline = new List<Piece>();
            Walk(parent.ChildNodes, format, inline, result, lineStart);
            Flush(inline, result, lineStart);
            return result;
        }

        private static void Flush(List<Piece> inline, List<Block> result, bool lineStart)
        {
            if (inline.Count == 0)
            {
                return;
            }

            var text = MarkdownText.Inline(inline, lineStart);
            inline.Clear();
            if (text.Length > 0)
            {
                result.Add(new Block(text));
            }
        }

        private void Walk(IEnumerable<INode> nodes, Format format, List<Piece> inline, List<Block> result, bool lineStart)
        {
            foreach (var node in nodes)
            {
                switch (node)
                {
                    case IText text:
                        AddText(inline, text.Data, format);
                        break;
                    case IElement element when !IsSkipped(element):
                        var name = element.LocalName;
                        if (Blocks.Contains(name))
                        {
                            Flush(inline, result, lineStart);
                            result.AddRange(BlockElement(element, format, lineStart));
                        }
                        else
                        {
                            InlineElement(element, name, format, inline, result, lineStart);
                        }

                        break;
                }
            }
        }

        private void InlineElement(IElement element, string name, Format format, List<Piece> inline, List<Block> result, bool lineStart)
        {
            switch (name)
            {
                case "br":
                    inline.Add(new Piece("\n", format.Bold, format.Italic, format.Strike, false, format.Url));
                    return;
                case "img":
                    _images++;
                    return;
                case "wbr":
                    return;
            }

            var inner = name switch
            {
                "b" or "strong" => format with { Bold = true },
                "i" or "em" or "cite" or "dfn" or "var" => format with { Italic = true },
                "s" or "strike" or "del" => format with { Strike = true },
                "code" or "kbd" or "samp" or "tt" => format with { Code = true },
                "a" when LinkUrl(element) is { } url => format with { Url = url },
                _ => format
            };

            Walk(element.ChildNodes, inner, inline, result, lineStart);
        }

        private static void AddText(List<Piece> inline, string data, Format format)
        {
            var text = Whitespace().Replace(data, " ");
            if (text.Length == 0)
            {
                return;
            }

            if (inline.Count > 0 && inline[^1].Text.EndsWith(' ') && text.StartsWith(' '))
            {
                text = text[1..];
            }

            if (text.Length > 0)
            {
                inline.Add(new Piece(text, format.Bold, format.Italic, format.Strike, format.Code, format.Url));
            }
        }

        private bool IsSkipped(IElement element)
        {
            var name = element.LocalName;
            if (Skipped.Contains(name) || element.HasAttribute("hidden") || element.GetAttribute("aria-hidden") == "true")
            {
                return true;
            }

            if (element.GetAttribute("style") is { Length: > 0 } style && HiddenStyle().IsMatch(style))
            {
                return true;
            }

            return Pages.Contains(name) || (hasMainContent && PageParts.Contains(name) && !HasAncestor(element, "main", "article"));
        }

        private static bool HasAncestor(IElement element, params string[] names)
        {
            for (var parent = element.ParentElement; parent is not null; parent = parent.ParentElement)
            {
                if (names.Contains(parent.LocalName))
                {
                    return true;
                }
            }

            return false;
        }

        private static string? LinkUrl(IElement element)
        {
            var href = element.GetAttribute("href")?.Trim();
            if (string.IsNullOrEmpty(href) || !Uri.TryCreate(href, UriKind.Absolute, out var uri) || !AllowedSchemes.Contains(uri.Scheme))
            {
                return null;
            }

            return href;
        }

        // ----- Blok-elementer -----

        private IEnumerable<Block> BlockElement(IElement element, Format format, bool lineStart)
        {
            var name = element.LocalName;
            switch (name)
            {
                case "h1" or "h2" or "h3" or "h4" or "h5" or "h6":
                    var pieces = new List<Piece>();
                    Walk(element.ChildNodes, format, pieces, [], false);
                    var heading = MarkdownText.Heading(name[1] - '0', MarkdownText.Inline(pieces.Select(x => x with { Bold = false, Italic = false, Strike = false }), lineStart: false));
                    return heading.Length > 0 ? [new Block(heading)] : [];
                case "hr":
                    return [new Block("---")];
                case "pre":
                    var code = PreText(element);
                    var fenced = MarkdownText.Fence(code, Language(element));
                    return fenced.Length > 0 ? [new Block(fenced)] : [];
                case "blockquote":
                    var quoted = string.Join("\n\n", Convert(element, format, lineStart).Select(x => x.Text));
                    return quoted.Length > 0 ? [new Block(MarkdownText.Quote(quoted))] : [];
                case "ul" or "ol":
                    var list = ListBlock(element, format, lineStart);
                    return list.Length > 0 ? [new Block(list, IsList: true)] : [];
                case "table":
                    return TableBlocks(element, format, lineStart);
                case "dt":
                    return Convert(element, format with { Bold = true }, lineStart);
                default:
                    return Convert(element, format, lineStart);
            }
        }

        private static string Language(IElement pre)
        {
            var code = pre.QuerySelector("code") ?? pre;
            foreach (var className in code.ClassList.Concat(pre.ClassList))
            {
                var match = LanguageClass().Match(className);
                if (match.Success)
                {
                    return match.Groups[1].Value;
                }
            }

            return string.Empty;
        }

        private static string PreText(IElement pre)
        {
            var text = new System.Text.StringBuilder();
            AppendPreText(pre, text);
            return text.ToString().Trim('\n');
        }

        private static void AppendPreText(INode node, System.Text.StringBuilder text)
        {
            foreach (var child in node.ChildNodes)
            {
                switch (child)
                {
                    case IText value:
                        text.Append(value.Data);
                        break;
                    case IElement { LocalName: "br" }:
                        text.Append('\n');
                        break;
                    case IElement element when !Skipped.Contains(element.LocalName):
                        AppendPreText(element, text);
                        break;
                }
            }
        }

        // ----- Lister -----

        private string ListBlock(IElement list, Format format, bool lineStart)
        {
            var ordered = list.LocalName == "ol";
            var number = ordered && int.TryParse(list.GetAttribute("start"), out var start) ? start : 1;
            var items = new List<string>();
            foreach (var child in list.Children)
            {
                if (child.LocalName is "ul" or "ol")
                {
                    // Skrevet som en liste i en liste uden et punkt om den: den hører til det forrige punkt.
                    var nested = ListBlock(child, format, lineStart);
                    if (nested.Length > 0)
                    {
                        if (items.Count == 0)
                        {
                            items.Add(nested);
                        }
                        else
                        {
                            items[^1] += "\n" + Indent(nested, items[^1].StartsWith("- ", StringComparison.Ordinal) ? 2 : MarkerWidth(items[^1]));
                        }
                    }

                    continue;
                }

                if (child.LocalName != "li" || IsSkipped(child))
                {
                    continue;
                }

                var marker = ordered ? $"{number}. " : "- ";
                number++;
                var blocks = Convert(child, format, lineStart);
                if (blocks.Count == 0)
                {
                    continue;
                }

                var indent = new string(' ', marker.Length);
                var item = new System.Text.StringBuilder(marker).Append(blocks[0].Text.Replace("\n", "\n" + indent));
                for (var i = 1; i < blocks.Count; i++)
                {
                    item.Append(blocks[i].IsList ? "\n" : "\n\n").Append(Indent(blocks[i].Text, marker.Length));
                }

                items.Add(item.ToString());
            }

            return string.Join('\n', items);
        }

        private static int MarkerWidth(string item)
        {
            var match = OrderedMarker().Match(item);
            return match.Success ? match.Length : 2;
        }

        private static string Indent(string text, int width)
        {
            var indent = new string(' ', width);
            return string.Join('\n', text.Split('\n').Select(x => x.Length == 0 ? x : indent + x));
        }

        // ----- Tabeller -----

        private IEnumerable<Block> TableBlocks(IElement table, Format format, bool lineStart)
        {
            var rows = new List<IElement>();
            foreach (var child in table.Children)
            {
                if (child.LocalName == "tr")
                {
                    rows.Add(child);
                }
                else if (child.LocalName is "thead" or "tbody" or "tfoot")
                {
                    rows.AddRange(child.Children.Where(x => x.LocalName == "tr"));
                }
            }

            var caption = table.Children.FirstOrDefault(x => x.LocalName == "caption");
            var blocks = new List<Block>();
            if (caption is not null)
            {
                blocks.AddRange(Convert(caption, format with { Bold = true }, lineStart));
            }

            var cells = rows.Select(x => x.Children.Where(c => c.LocalName is "td" or "th").ToList()).Where(x => x.Count > 0).ToList();
            if (cells.Count == 0)
            {
                return blocks;
            }

            // En tabel, der bruges til layout (én celle eller en tabel i en celle), læses som almindelige afsnit.
            if (cells.Count == 1 && cells[0].Count == 1 || cells.Any(row => row.Any(cell => cell.QuerySelector("table") is not null)))
            {
                foreach (var cell in cells.SelectMany(x => x))
                {
                    blocks.AddRange(Convert(cell, format, lineStart));
                }

                return blocks;
            }

            var data = new List<IReadOnlyList<string>>();
            foreach (var row in cells)
            {
                var line = new List<string>();
                foreach (var cell in row)
                {
                    line.Add(string.Join("\n", Convert(cell, format, lineStart: false).Select(x => x.Text)));
                    var span = int.TryParse(cell.GetAttribute("colspan"), out var colspan) ? Math.Clamp(colspan, 1, 64) : 1;
                    line.AddRange(Enumerable.Repeat(string.Empty, span - 1));
                }

                data.Add(line);
            }

            blocks.Add(new Block(MarkdownText.Table(data)));
            return blocks;
        }
    }

    [GeneratedRegex(@"[ \t\r\n\f]+")]
    private static partial Regex Whitespace();

    [GeneratedRegex(@"display\s*:\s*none|visibility\s*:\s*hidden", RegexOptions.IgnoreCase)]
    private static partial Regex HiddenStyle();

    [GeneratedRegex(@"^(?:language|lang)-([A-Za-z0-9+#._-]{1,30})$", RegexOptions.IgnoreCase)]
    private static partial Regex LanguageClass();

    [GeneratedRegex(@"^\d+\. ")]
    private static partial Regex OrderedMarker();
}
