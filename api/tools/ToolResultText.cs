using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace api.Tools;

/// <summary>Et værktøjssvar, når det er længere end det, modellen må få (Tools:MaxResultChars eller pladsen i kontekstvinduet, step 83). Ren hjælper.</summary>
public static class ToolResultText
{
    /// <summary>Så mange felter får tal i noten om en afkortet liste. Resten nævnes ikke.</summary>
    private const int MaxSummaryFields = 10;

    private static readonly JsonSerializerOptions Compact = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>
    /// Et langt svar afkortes, så modellen får en tydelig besked om, hvad der mangler. Er svaret JSON med en liste (fx målinger fra en MCP-server), beholdes
    /// de første og de sidste elementer, og en note før svaret har tal for hele listen: antallet, første og sidste tidspunkt og laveste, højeste og
    /// gennemsnit for hvert tal-felt. Så kan modellen stadig lave en statistik over hele perioden (step 83: målingerne for et døgn var for store til
    /// kontekstvinduet). Andet afkortes i midten, så både begyndelsen og slutningen kommer med: lister står ofte med det nyeste sidst, og afkortede vi
    /// kun enden, ville modellen svare med en gammel værdi som den nuværende (livetesten mod en Dexcom-MCP-server: 3 af 3 forkerte svar med afkortning
    /// af enden og 3 af 3 rigtige med begyndelse og slutning). Svaret er højst length tegn plus beskeden.
    /// </summary>
    public static string ForModel(string text, int length)
    {
        if (text.Length <= length)
        {
            return text;
        }

        // Et svar, der allerede er afkortet med noten (fx når prompten skal gøres mindre igen, step 83), beholder hele noten: den har tallene for hele
        // listen. Kun JSON'en efter den afkortes (step 86: før blev noten skåret midt i, og en ny note sagde »Brug ikke noget, du ikke kan se«).
        if (text.StartsWith(NotePrefix, StringComparison.Ordinal) && text.IndexOf(NoteEnd, StringComparison.Ordinal) is var end and > 0)
        {
            var note = text[..(end + 1)];
            var rest = text[(end + NoteEnd.Length)..];
            return length - note.Length - 2 >= MinRestAfterNote
                ? note + "\n\n" + ShortenText(rest, length - note.Length - 2)
                : note + "\n\n" + ItemsLeftOut;
        }

        return ShortenJsonList(text, length) ?? ShortenText(text, length);
    }

    /// <summary>Starten af noten om en afkortet liste.</summary>
    public const string NotePrefix = "[Svaret er afkortet.";

    private const string NoteEnd = "]\n\n";

    /// <summary>Så meget skal der være plads til efter noten, før noget af listen kommer med igen. Ellers står kun noten der.</summary>
    private const int MinRestAfterNote = 200;

    private const string ItemsLeftOut = "[Elementerne er udeladt af pladshensyn. Brug tallene i noten ovenfor.]";

    /// <summary>Afkortning i midten med en besked om, hvor meget der mangler.</summary>
    private static string ShortenText(string text, int length)
    {
        var keep = Math.Max(1, length / 2);
        var headLength = keep;
        if (char.IsHighSurrogate(text[headLength - 1]))
        {
            headLength--;
        }

        var tailStart = text.Length - keep;
        if (char.IsLowSurrogate(text[tailStart]))
        {
            tailStart++;
        }

        var omitted = tailStart - headLength;
        return text[..headLength] +
            $"\n\n[… {omitted} tegn er udeladt midt i svaret, som i alt er {text.Length} tegn. Du ser begyndelsen og slutningen. " +
            "Brug ikke noget, du ikke kan se, og gæt ikke. Skal du bruge det udeladte, så kald funktionen igen med en snævrere forespørgsel, fx en kortere periode. …]\n\n" +
            text[tailStart..];
    }

    /// <summary>
    /// JSON, hvis største liste afkortes til de første og sidste elementer med noten om hele listen (uden elementer, når selv to er for mange), eller
    /// null, når svaret ikke er JSON med en liste, eller når noten alene er for lang.
    /// </summary>
    private static string? ShortenJsonList(string text, int length)
    {
        var trimmed = text.TrimStart();
        if (trimmed.Length == 0 || trimmed[0] is not ('{' or '['))
        {
            return null;
        }

        JsonNode? root;
        try
        {
            root = JsonNode.Parse(trimmed);
        }
        catch (JsonException)
        {
            return null;
        }

        if (root is null || LargestList(root, string.Empty, 0) is not { } found || found.List.Count < 3)
        {
            return null;
        }

        var (list, path) = found;
        var items = list.Select(x => x?.DeepClone()).ToList();
        var summary = Summary(items);

        // Flest mulige elementer, der kan være der: lige mange fra begyndelsen og slutningen (et ekstra fra begyndelsen ved et ulige antal).
        string? best = null;
        int low = 2, high = items.Count - 1;
        while (low <= high)
        {
            var keep = (low + high) / 2;
            var candidate = Render(root, list, items, keep, path, summary);
            if (candidate.Length <= length)
            {
                best = candidate;
                low = keep + 1;
            }
            else
            {
                high = keep - 1;
            }
        }

        // Er selv to elementer for meget, får modellen tallene for hele listen uden elementerne.
        return best ?? (Render(root, list, items, 0, path, summary) is var empty && empty.Length <= length ? empty : null);
    }

    private static string Render(JsonNode root, JsonArray list, List<JsonNode?> items, int keep, string path, string summary)
    {
        var head = (keep + 1) / 2;
        var tail = keep - head;
        list.Clear();
        foreach (var item in items.Take(head).Concat(items.Skip(items.Count - tail)))
        {
            list.Add(item?.DeepClone());
        }

        var name = path.Length == 0 ? "Listen" : $"Listen \"{path}\"";
        var shown = keep == 0
            ? "og ingen af dem er med nedenfor."
            : $"og kun de første {head} og de sidste {tail} er med nedenfor; {items.Count - keep} er udeladt i midten.";
        // Step 86: tallene står først og siges at være regnet ud over hele listen, så en lille model bruger dem direkte. Med »Brug tallene her til
        // spørgsmål om hele listen« efter tallene svarede gemma4:e4b-it-qat, at den ikke kunne beregne gennemsnittet af 288 værdier.
        var numbers = summary.Length == 0
            ? string.Empty
            : $" Tallene her er allerede regnet ud over alle {items.Count} elementer, så brug dem direkte i dit svar (fx gennemsnit, laveste og højeste " +
              $"værdi): {summary}.";
        var note = $"{NotePrefix} {name} har {items.Count} elementer, {shown}{numbers} Gæt ikke på de udeladte elementer. Skal du bruge dem, så kald " +
                   "funktionen igen med en snævrere forespørgsel, fx en kortere periode.]";
        return note + "\n\n" + root.ToJsonString(Compact);
    }

    /// <summary>Den største liste i svaret (målt i tegn), højst tre niveauer nede, og stien til den (fx "readings" eller "data.items").</summary>
    private static (JsonArray List, string Path)? LargestList(JsonNode node, string path, int depth)
    {
        (JsonArray List, string Path)? best = null;
        var bestLength = 0;
        void Consider((JsonArray List, string Path)? candidate)
        {
            if (candidate is { } found && found.List.ToJsonString().Length is var size && size > bestLength)
            {
                best = found;
                bestLength = size;
            }
        }

        switch (node)
        {
            case JsonArray array:
                Consider((array, path));
                break;
            case JsonObject obj when depth < 3:
                foreach (var (name, value) in obj)
                {
                    if (value is not null)
                    {
                        Consider(LargestList(value, path.Length == 0 ? name : $"{path}.{name}", depth + 1));
                    }
                }

                break;
        }

        return best;
    }

    /// <summary>
    /// Tallene for hele listen: for elementer, der er tal, laveste, højeste og gennemsnit, og for elementer, der er objekter, det samme for hvert felt
    /// med tal og første og sidste tidspunkt for hvert felt med et tidspunkt. Tom, når listen ikke har tal eller tidspunkter.
    /// </summary>
    private static string Summary(List<JsonNode?> items)
    {
        var numbers = new Dictionary<string, List<double>>();
        var times = new Dictionary<string, (DateTimeOffset First, DateTimeOffset Last, string FirstText, string LastText)>();
        var order = new List<string>();
        foreach (var item in items)
        {
            if (item is JsonValue value)
            {
                Add(string.Empty, value);
            }
            else if (item is JsonObject obj)
            {
                foreach (var (name, field) in obj)
                {
                    if (field is JsonValue fieldValue)
                    {
                        Add(name, fieldValue);
                    }
                }
            }
        }

        void Add(string name, JsonValue value)
        {
            if (value.GetValueKind() == JsonValueKind.Number && value.TryGetValue<double>(out var number))
            {
                if (!numbers.TryGetValue(name, out var list))
                {
                    numbers[name] = list = [];
                    if (!order.Contains(name))
                    {
                        order.Add(name);
                    }
                }

                list.Add(number);
            }
            else if (value.GetValueKind() == JsonValueKind.String && value.GetValue<string>() is { Length: >= 10 } text && char.IsAsciiDigit(text[0]) &&
                     text[4] == '-' && DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var time))
            {
                if (times.TryGetValue(name, out var range))
                {
                    times[name] = (time < range.First ? time : range.First, time > range.Last ? time : range.Last,
                        time < range.First ? text : range.FirstText, time > range.Last ? text : range.LastText);
                }
                else
                {
                    times[name] = (time, time, text, text);
                    if (!order.Contains(name))
                    {
                        order.Add(name);
                    }
                }
            }
        }

        // Tallene før tidspunkterne, så gennemsnittet står tidligt i noten (step 86).
        var numberParts = new List<string>();
        var timeParts = new List<string>();
        foreach (var name in order.Take(MaxSummaryFields))
        {
            var label = name.Length == 0 ? "værdierne" : name;
            if (numbers.TryGetValue(name, out var list))
            {
                numberParts.Add($"{label}: gennemsnit {Format(list.Average())}, laveste {Format(list.Min())}, højeste {Format(list.Max())} ({list.Count} tal)");
            }
            else if (times.TryGetValue(name, out var range))
            {
                timeParts.Add($"{label}: første {range.FirstText}, sidste {range.LastText}");
            }
        }

        return string.Join("; ", numberParts.Concat(timeParts));
    }

    private static string Format(double value) => Math.Round(value, 2).ToString("0.##", CultureInfo.InvariantCulture);
}
