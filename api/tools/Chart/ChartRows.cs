using System.Text.Json;

namespace api.Tools.Chart;

/// <summary>
/// Finder rækkerne i resultatet af en funktion til et diagram (step 95). Et resultat fra en ekstern MCP-server er tekst, oftest JSON: en liste af
/// objekter, eller et objekt med listen i en egenskab (fx <c>{"readings":[…]}</c>), og nogle gange pakket ind i <c>content</c> eller i en tekst.
/// Ren hjælper uden afhængigheder.
/// </summary>
public static class ChartRows
{
    private const int MaxDepth = 4;

    /// <summary>Så mange feltnavne nævner en fejl.</summary>
    private const int MaxFieldNames = 20;

    /// <summary>Rækkerne (objekter) i resultatet, eller en tom liste, når der ingen er. Elementerne er kopier, der kan bruges uden dokumentet.</summary>
    public static List<JsonElement> Find(string? result)
    {
        if (string.IsNullOrWhiteSpace(result) || !TryParse(result, out var document))
        {
            return [];
        }

        using (document)
        {
            return (FindRows(document!.RootElement, 0) ?? []).Select(x => x.Clone()).ToList();
        }
    }

    /// <summary>Navnene på felterne i den første række (højst 20), til en fejl, der hjælper modellen med at vælge.</summary>
    public static List<string> FieldNames(IReadOnlyList<JsonElement> rows)
    {
        var names = new List<string>();
        if (rows.Count > 0 && rows[0].ValueKind == JsonValueKind.Object)
        {
            Collect(rows[0], string.Empty, names, 0);
        }

        return names.Take(MaxFieldNames).ToList();
    }

    /// <summary>
    /// Værdien af et felt i en række. Navnet er uden forskel på store og små bogstaver, og et punktum går ned i et objekt (<c>value.mmol</c>).
    /// null, når feltet ikke findes.
    /// </summary>
    public static JsonElement? Field(JsonElement row, string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        var current = row;
        foreach (var part in path.Split('.', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            if (current.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            JsonElement? next = null;
            foreach (var property in current.EnumerateObject())
            {
                if (string.Equals(property.Name, part, StringComparison.OrdinalIgnoreCase))
                {
                    next = property.Value;
                    break;
                }
            }

            if (next is null)
            {
                return null;
            }

            current = next.Value;
        }

        return current;
    }

    private static void Collect(JsonElement element, string prefix, List<string> names, int depth)
    {
        foreach (var property in element.EnumerateObject())
        {
            var name = prefix + property.Name;
            if (property.Value.ValueKind == JsonValueKind.Object && depth < 1)
            {
                Collect(property.Value, name + ".", names, depth + 1);
            }
            else
            {
                names.Add(name);
            }
        }
    }

    private static List<JsonElement>? FindRows(JsonElement element, int depth)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Array:
            {
                var objects = element.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.Object).ToList();
                return objects.Count > 0 ? objects : null;
            }

            case JsonValueKind.Object:
            {
                if (depth >= MaxDepth)
                {
                    return null;
                }

                // En MCP-svar: {"content":[{"type":"text","text":"[…]"}]}.
                if (Field(element, "content") is { ValueKind: JsonValueKind.Array } content)
                {
                    var text = string.Concat(content.EnumerateArray()
                        .Select(x => Field(x, "text") is { ValueKind: JsonValueKind.String } t ? t.GetString() : null)
                        .Where(x => !string.IsNullOrEmpty(x)));
                    if (text.Length > 0 && TryParse(text, out var inner))
                    {
                        // Kopien lever videre, når det indre dokument er lukket.
                        using (inner)
                        {
                            return FindRows(inner!.RootElement, depth + 1)?.Select(x => x.Clone()).ToList();
                        }
                    }
                }

                foreach (var property in element.EnumerateObject())
                {
                    if (property.Value.ValueKind is JsonValueKind.Array or JsonValueKind.Object or JsonValueKind.String &&
                        FindRows(property.Value, depth + 1) is { } rows)
                    {
                        return rows;
                    }
                }

                return null;
            }

            case JsonValueKind.String when depth < MaxDepth:
            {
                var text = element.GetString();
                if (!string.IsNullOrWhiteSpace(text) && text.TrimStart() is ['[' or '{', ..] && TryParse(text, out var inner))
                {
                    using (inner)
                    {
                        return FindRows(inner!.RootElement, depth + 1)?.Select(x => x.Clone()).ToList();
                    }
                }

                return null;
            }

            default:
                return null;
        }
    }

    /// <summary>Læser teksten som JSON, også når der står noget foran eller efter selve listen eller objektet.</summary>
    private static bool TryParse(string text, out JsonDocument? document)
    {
        var trimmed = text.Trim();
        try
        {
            document = JsonDocument.Parse(trimmed);
            return true;
        }
        catch (JsonException)
        {
            // Prøver stykket fra det første til det sidste tegn i en liste eller et objekt.
        }

        var start = trimmed.IndexOfAny(['[', '{']);
        var end = trimmed.LastIndexOfAny([']', '}']);
        if (start >= 0 && end > start)
        {
            try
            {
                document = JsonDocument.Parse(trimmed[start..(end + 1)]);
                return true;
            }
            catch (JsonException)
            {
                // Ingen JSON i teksten.
            }
        }

        document = null;
        return false;
    }
}
