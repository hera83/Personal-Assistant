using System.Text.Encodings.Web;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;

namespace api.Extensions;

/// <summary>
/// En JSON- eller XML-fil som en kodeblok med indrykket indhold (step 53). Indholdet bliver ikke ændret: JSON har sine tal, som de stod, og XML sine
/// navne og værdier. Er filen ikke gyldig, står den som den er, med en advarsel. XML læses uden DTD'er og eksterne enheder (XXE), så en fil aldrig kan få
/// fat i andre filer eller adresser. Ren hjælper.
/// </summary>
public static class DataMarkdownConverter
{
    private static readonly JsonDocumentOptions JsonRead = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true, MaxDepth = 256 };

    private static readonly JsonWriterOptions JsonWrite = new() { Indented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static MarkdownConversionResult JsonToMarkdown(Stream stream, int maxChars = int.MaxValue) =>
        JsonToMarkdown(MarkdownText.ReadText(stream), maxChars);

    public static MarkdownConversionResult JsonToMarkdown(string text, int maxChars = int.MaxValue)
    {
        try
        {
            using var document = JsonDocument.Parse(text.TrimStart('﻿'), JsonRead);
            using var buffer = new MemoryStream();
            using (var writer = new Utf8JsonWriter(buffer, JsonWrite))
            {
                document.WriteTo(writer);
            }

            return MarkdownText.FencedResult(System.Text.Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length), "json", maxChars);
        }
        catch (JsonException)
        {
            return MarkdownText.FencedResult(text, "json", maxChars, ["Filen er ikke gyldig JSON og står, som den er."]);
        }
    }

    public static MarkdownConversionResult XmlToMarkdown(Stream stream, int maxChars = int.MaxValue) =>
        XmlToMarkdown(MarkdownText.ReadText(stream), maxChars);

    public static MarkdownConversionResult XmlToMarkdown(string text, int maxChars = int.MaxValue)
    {
        try
        {
            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                MaxCharactersFromEntities = 0,
                MaxCharactersInDocument = 256L * 1024 * 1024,
                IgnoreWhitespace = true,
                IgnoreComments = false
            };
            using var reader = XmlReader.Create(new StringReader(text.TrimStart('﻿')), settings);
            var document = XDocument.Load(reader, LoadOptions.None);
            var declaration = document.Declaration is null ? string.Empty : document.Declaration + "\n";
            return MarkdownText.FencedResult(declaration + document.ToString(SaveOptions.None), "xml", maxChars);
        }
        catch (XmlException ex)
        {
            var warning = ex.Message.Contains("DTD", StringComparison.OrdinalIgnoreCase)
                ? "Filen har en DTD, som ikke læses (sikkerhed), og står, som den er."
                : "Filen er ikke gyldig XML og står, som den er.";
            return MarkdownText.FencedResult(text, "xml", maxChars, [warning]);
        }
    }
}
