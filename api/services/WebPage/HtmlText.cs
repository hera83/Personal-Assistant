using System.Text;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;

namespace api.Services.WebPage;

/// <summary>
/// HTML til læsbar tekst for sprogmodellen: titlen og sidens hovedindhold (main eller article, ellers body) uden scripts, styles,
/// menuer, sidefødder, formularer og skjulte elementer. Overskrifter bliver "#", punkter "- " og tabelrækker celler med " | ".
/// Links bliver til deres tekst. Ren hjælper.
/// </summary>
public static class HtmlText
{
    /// <summary>Elementer, hvis indhold aldrig er en del af teksten.</summary>
    private static readonly HashSet<string> Skipped = new(StringComparer.OrdinalIgnoreCase)
    {
        "head", "script", "style", "noscript", "template", "svg", "canvas", "iframe", "object", "embed", "img", "picture", "video", "audio",
        "nav", "footer", "aside", "form", "button", "select", "input", "textarea", "dialog", "menu"
    };

    /// <summary>ARIA-roller for menuer, navigation, sidefod og sidebjælker, som springes over ligesom nav, footer og aside.</summary>
    private static readonly HashSet<string> SkippedRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        "navigation", "menu", "menubar", "toolbar", "search", "contentinfo", "complementary", "dialog", "alertdialog", "tooltip"
    };

    /// <summary>Elementer, der står på deres egne linjer.</summary>
    private static readonly HashSet<string> Blocks = new(StringComparer.OrdinalIgnoreCase)
    {
        "p", "div", "section", "article", "main", "header", "ul", "ol", "table", "thead", "tbody", "tfoot", "blockquote", "figure",
        "figcaption", "dl", "dt", "dd", "address", "details", "summary", "hr", "center"
    };

    /// <summary>Under så mange tegn bruges hele siden i stedet for main eller article (fx en tom main på en side bygget med JavaScript).</summary>
    private const int MinMainChars = 200;

    public static (string? Title, string Text) Convert(string html)
    {
        var document = new HtmlParser().ParseDocument(html);
        var title = Clean(document.QuerySelector("meta[property='og:title']")?.GetAttribute("content")) ?? Clean(document.Title);
        var main = document.QuerySelector("main, [role='main']") ?? document.QuerySelector("article");
        var root = main is not null && (Clean(main.TextContent)?.Length ?? 0) >= MinMainChars ? main : (INode?)document.Body ?? document;
        var text = new PlainText();
        Walk(root, text);
        return (title, text.ToString());
    }

    private static void Walk(INode node, PlainText text)
    {
        foreach (var child in node.ChildNodes)
        {
            switch (child)
            {
                case IText textNode:
                    text.Append(textNode.Data);
                    break;
                case IElement element:
                    WalkElement(element, text);
                    break;
            }
        }
    }

    private static void WalkElement(IElement element, PlainText text)
    {
        var name = element.LocalName;
        if (Skipped.Contains(name) || IsHidden(element) || SkippedRoles.Contains(element.GetAttribute("role") ?? string.Empty) || IsLanguageMenu(element))
        {
            return;
        }

        switch (name)
        {
            case "br":
                text.LineBreak();
                return;
            case "h1" or "h2" or "h3" or "h4" or "h5" or "h6":
                text.Paragraph();
                text.Prefix(new string('#', name[1] - '0') + " ");
                Walk(element, text);
                text.Paragraph();
                return;
            case "li":
                text.LineBreak();
                text.Prefix("- ");
                Walk(element, text);
                text.LineBreak();
                return;
            case "pre":
                text.Paragraph();
                text.Preformatted(element.TextContent);
                text.Paragraph();
                return;
            case "tr":
                text.LineBreak();
                var first = true;
                foreach (var cell in element.Children.Where(x => x.LocalName is "td" or "th"))
                {
                    if (!first)
                    {
                        text.Append(" | ");
                    }

                    Walk(cell, text);
                    first = false;
                }

                text.LineBreak();
                return;
        }

        if (Blocks.Contains(name))
        {
            text.Paragraph();
            Walk(element, text);
            text.Paragraph();
            return;
        }

        Walk(element, text);
    }

    /// <summary>
    /// En sprogvælger: en liste med mindst 3 links, hvor mindst 80 % peger på siden på et andet sprog (hreflang). Wikipedia har fx
    /// over 100 sprog i en menu inde i main, som ellers ville fylde det første stykke tekst.
    /// </summary>
    private static bool IsLanguageMenu(IElement element)
    {
        if (element.LocalName is not ("ul" or "ol"))
        {
            return false;
        }

        var links = element.QuerySelectorAll("a[href]");
        return links.Length >= 3 && links.Count(x => x.HasAttribute("hreflang")) >= links.Length * 0.8;
    }

    private static bool IsHidden(IElement element) =>
        element.HasAttribute("hidden") ||
        string.Equals(element.GetAttribute("aria-hidden"), "true", StringComparison.OrdinalIgnoreCase) ||
        (element.GetAttribute("style")?.Replace(" ", string.Empty).Contains("display:none", StringComparison.OrdinalIgnoreCase) ?? false);

    private static string? Clean(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    /// <summary>Tekst med samlede mellemrum, højst én tom linje i træk og ingen mellemrum i starten af en linje.</summary>
    private sealed class PlainText
    {
        private readonly StringBuilder _text = new();
        private bool _pendingSpace;
        private bool _lineStart = true;
        private int _newlines = 2;

        public void Append(string value)
        {
            foreach (var ch in value)
            {
                // Blød bindestreg og tegn uden bredde ses ikke på siden, men deler ord i teksten.
                if (ch is '\u00AD' or '\u200B' or '\uFEFF')
                {
                    continue;
                }

                // IsWhiteSpace dækker også hårde mellemrum (&nbsp;).
                if (char.IsWhiteSpace(ch))
                {
                    _pendingSpace = true;
                    continue;
                }

                if (_pendingSpace && !_lineStart)
                {
                    _text.Append(' ');
                }

                _text.Append(ch);
                _pendingSpace = false;
                _lineStart = false;
                _newlines = 0;
            }
        }

        public void Prefix(string value)
        {
            _text.Append(value);
            _pendingSpace = false;
            _lineStart = true;
            _newlines = 0;
        }

        public void Preformatted(string value)
        {
            var lines = value.Replace("\r\n", "\n").Split('\n');
            for (var i = 0; i < lines.Length; i++)
            {
                if (i > 0)
                {
                    _text.Append('\n');
                }

                _text.Append(lines[i].TrimEnd());
            }

            _pendingSpace = false;
            _lineStart = false;
            _newlines = 0;
        }

        public void LineBreak()
        {
            if (_text.Length > 0 && _newlines < 1)
            {
                _text.Append('\n');
                _newlines = 1;
            }

            _pendingSpace = false;
            _lineStart = true;
        }

        public void Paragraph()
        {
            if (_text.Length > 0)
            {
                while (_newlines < 2)
                {
                    _text.Append('\n');
                    _newlines++;
                }
            }

            _pendingSpace = false;
            _lineStart = true;
        }

        public override string ToString() => _text.ToString().Trim();
    }
}
