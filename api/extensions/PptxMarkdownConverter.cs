using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using Drawing = DocumentFormat.OpenXml.Drawing;
using Piece = api.Extensions.MarkdownText.Piece;
using Presentation = DocumentFormat.OpenXml.Presentation;

namespace api.Extensions;

/// <summary>
/// En PowerPoint-fil (.pptx) som Markdown (step 53), læst med Open XML SDK: hvert slide er en overskrift (## Slide 3: Titel) efterfulgt af teksten på
/// sliden i den rækkefølge, den ligger i, og slidens noter som et citat (Noter). Punkter i en indholdsboks bliver en punktliste i flere niveauer, tekst i
/// andre bokse bliver afsnit (en liste, hvis boksen selv har punkttegn eller numre), og tabeller bliver Markdown-tabeller. Fed, kursiv, overstreget og
/// links følger med. Skjulte slides kommer med og er mærket "(skjult)". Billeder og diagrammer kommer ikke med og står som advarsler. Ren hjælper:
/// den læser kun den stream, den får, som skal kunne søges i.
/// </summary>
public static class PptxMarkdownConverter
{
    public static MarkdownConversionResult ToMarkdown(Stream stream, int maxChars = int.MaxValue)
    {
        try
        {
            using var document = PresentationDocument.Open(stream, false);
            return new Converter(maxChars).Run(document);
        }
        catch (Exception ex) when (ex is not (ConversionException or OperationCanceledException))
        {
            throw MarkdownText.OfficeFailure(stream, "PowerPoint-filen", ex);
        }
    }

    private sealed class Converter(int maxChars)
    {
        private readonly MarkdownText.Writer _writer = new(maxChars);
        private readonly MarkdownText.ListState _list = new();
        private bool _inList;
        private int _images;
        private int _figures;

        public MarkdownConversionResult Run(PresentationDocument document)
        {
            var presentation = document.PresentationPart;
            var ids = presentation?.Presentation?.SlideIdList?.Elements<Presentation.SlideId>().ToList() ?? [];
            var number = 0;
            foreach (var id in ids)
            {
                if (_writer.IsFull)
                {
                    break;
                }

                if (id.RelationshipId?.Value is not { } relationship || presentation!.GetPartById(relationship) is not SlidePart slide)
                {
                    continue;
                }

                number++;
                Slide(slide, number);
            }

            List<string> warnings = [];
            if (_images > 0)
            {
                warnings.Add($"{MarkdownText.Count(_images, "billede", "billeder")} blev ikke med.");
            }

            if (_figures > 0)
            {
                warnings.Add($"{MarkdownText.Count(_figures, "diagram eller figur", "diagrammer eller figurer")} blev ikke med.");
            }

            return _writer.Finish(warnings);
        }

        private void Slide(SlidePart part, int number)
        {
            var tree = part.Slide?.CommonSlideData?.ShapeTree;
            if (tree is null)
            {
                return;
            }

            var title = TitleOf(tree);
            var hidden = part.Slide?.Show?.Value == false;
            var heading = $"Slide {number}" + (title.Length > 0 ? ": " + title : string.Empty) + (hidden ? " (skjult)" : string.Empty);
            Emit(MarkdownText.Heading(2, MarkdownText.Text(heading)));
            Walk(tree, part, skipTitle: true);

            var notes = NotesOf(part);
            if (notes.Length > 0)
            {
                Emit(MarkdownText.Quote("**Noter:** " + notes));
            }
        }

        private static string TitleOf(OpenXmlElement tree)
        {
            foreach (var shape in tree.Descendants<Presentation.Shape>())
            {
                if (IsTitle(shape) && shape.TextBody is { } body)
                {
                    var text = string.Join(" ", body.Elements<Drawing.Paragraph>().Select(x => string.Concat(x.Descendants<Drawing.Text>().Select(t => t.Text))).Where(x => x.Trim().Length > 0));
                    return string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
                }
            }

            return string.Empty;
        }

        private string NotesOf(SlidePart part)
        {
            var tree = part.NotesSlidePart?.NotesSlide?.CommonSlideData?.ShapeTree;
            if (tree is null)
            {
                return string.Empty;
            }

            List<string> paragraphs = [];
            foreach (var shape in tree.Descendants<Presentation.Shape>())
            {
                if (Placeholder(shape) is not { } placeholder || placeholder.Type?.Value != Presentation.PlaceholderValues.Body)
                {
                    continue;
                }

                foreach (var paragraph in shape.TextBody?.Elements<Drawing.Paragraph>() ?? [])
                {
                    var text = MarkdownText.Inline(Pieces(paragraph, part), lineStart: false);
                    if (text.Length > 0)
                    {
                        paragraphs.Add(text.Replace("\\\n", " ").Replace("\n", " "));
                    }
                }
            }

            return string.Join(" ", paragraphs);
        }

        private void Walk(OpenXmlElement container, SlidePart part, bool skipTitle)
        {
            foreach (var child in container.ChildElements)
            {
                if (_writer.IsFull)
                {
                    return;
                }

                switch (child)
                {
                    case Presentation.Shape shape:
                        ShapeText(shape, part, skipTitle);
                        break;
                    case Presentation.GroupShape group:
                        Walk(group, part, skipTitle);
                        break;
                    case Presentation.GraphicFrame frame:
                        Frame(frame, part);
                        break;
                    case Presentation.Picture:
                        _images++;
                        break;
                }
            }
        }

        private static Presentation.PlaceholderShape? Placeholder(Presentation.Shape shape) =>
            shape.NonVisualShapeProperties?.ApplicationNonVisualDrawingProperties?.GetFirstChild<Presentation.PlaceholderShape>();

        private static bool IsTitle(Presentation.Shape shape) =>
            Placeholder(shape) is { } placeholder &&
            (placeholder.Type?.Value == Presentation.PlaceholderValues.Title || placeholder.Type?.Value == Presentation.PlaceholderValues.CenteredTitle);

        private void ShapeText(Presentation.Shape shape, SlidePart part, bool skipTitle)
        {
            var placeholder = Placeholder(shape);
            if (placeholder is not null)
            {
                var type = placeholder.Type?.Value;
                if ((skipTitle && IsTitle(shape)) || type == Presentation.PlaceholderValues.SlideNumber || type == Presentation.PlaceholderValues.DateAndTime ||
                    type == Presentation.PlaceholderValues.Footer || type == Presentation.PlaceholderValues.Header || type == Presentation.PlaceholderValues.SlideImage)
                {
                    return;
                }
            }

            if (shape.TextBody is not { } body)
            {
                return;
            }

            // En indholdsboks (ikke en titel eller undertitel) har punkttegn, medmindre afsnittet selv slår dem fra.
            var isContent = placeholder is not null && !IsTitle(shape) && placeholder.Type?.Value != Presentation.PlaceholderValues.SubTitle;
            foreach (var paragraph in body.Elements<Drawing.Paragraph>())
            {
                var pieces = Pieces(paragraph, part);
                var text = MarkdownText.Inline(pieces);
                if (text.Length == 0)
                {
                    continue;
                }

                var properties = paragraph.ParagraphProperties;
                var ordered = properties?.GetFirstChild<Drawing.AutoNumberedBullet>() is not null;
                var bullet = ordered || properties?.GetFirstChild<Drawing.CharacterBullet>() is not null;
                var none = properties?.GetFirstChild<Drawing.NoBullet>() is not null;
                if (bullet || (isContent && !none))
                {
                    var level = Math.Clamp(properties?.Level?.Value ?? 0, 0, 8);
                    EmitItem(_list.Item(level, ordered, text));
                }
                else
                {
                    Emit(text);
                }
            }
        }

        private static List<Piece> Pieces(Drawing.Paragraph paragraph, SlidePart part)
        {
            var pieces = new List<Piece>();
            foreach (var child in paragraph.ChildElements)
            {
                switch (child)
                {
                    case Drawing.Run run when run.Text?.Text is { Length: > 0 } text:
                        var properties = run.RunProperties;
                        var strike = properties?.Strike is { HasValue: true } value && value.Value != Drawing.TextStrikeValues.NoStrike;
                        pieces.Add(new Piece(text, properties?.Bold?.Value ?? false, properties?.Italic?.Value ?? false, strike, false, Link(properties, part)));
                        break;
                    case Drawing.Field field when field.Text?.Text is { Length: > 0 } text:
                        pieces.Add(new Piece(text));
                        break;
                    case Drawing.Break:
                        pieces.Add(new Piece("\n"));
                        break;
                }
            }

            return pieces;
        }

        private static string? Link(Drawing.RunProperties? properties, SlidePart part)
        {
            var id = properties?.GetFirstChild<Drawing.HyperlinkOnClick>()?.Id?.Value;
            var uri = id is null ? null : part.HyperlinkRelationships.FirstOrDefault(x => x.Id == id)?.Uri;
            return uri is { IsAbsoluteUri: true } && uri.Scheme is "http" or "https" or "mailto" ? uri.AbsoluteUri : null;
        }

        private void Frame(Presentation.GraphicFrame frame, SlidePart part)
        {
            var table = frame.Descendants<Drawing.Table>().FirstOrDefault();
            if (table is null)
            {
                _figures++;
                return;
            }

            var rows = new List<IReadOnlyList<string>>();
            foreach (var row in table.Elements<Drawing.TableRow>())
            {
                var cells = new List<string>();
                foreach (var cell in row.Elements<Drawing.TableCell>())
                {
                    if (cell.HorizontalMerge?.Value == true)
                    {
                        continue;
                    }

                    var paragraphs = (cell.TextBody?.Elements<Drawing.Paragraph>() ?? [])
                        .Select(x => MarkdownText.Inline(Pieces(x, part), lineStart: false))
                        .Where(x => x.Length > 0);
                    cells.Add(string.Join("\n", paragraphs));
                    cells.AddRange(Enumerable.Repeat(string.Empty, Math.Clamp((int?)cell.GridSpan?.Value ?? 1, 1, 64) - 1));
                }

                if (cells.Any(x => x.Length > 0))
                {
                    rows.Add(cells);
                }
            }

            Emit(MarkdownText.Table(rows));
        }

        private void Emit(string block)
        {
            _writer.Block(block);
            _list.Reset();
            _inList = false;
        }

        private void EmitItem(string item)
        {
            if (_inList)
            {
                _writer.Line(item);
            }
            else
            {
                _writer.Block(item);
            }

            _inList = true;
        }
    }
}
