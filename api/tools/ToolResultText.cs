namespace api.Tools;

/// <summary>Et værktøjssvar, når det er længere end det, modellen må få (Tools:MaxResultChars). Ren hjælper.</summary>
public static class ToolResultText
{
    /// <summary>
    /// Et langt svar afkortes i midten, så både begyndelsen og slutningen kommer med, og modellen får en tydelig besked om, hvad der mangler.
    /// Slutningen beholdes, fordi lister ofte står med det nyeste sidst (fx målinger fra en MCP-server). Afkortede vi kun enden, ville modellen
    /// tro, at det sidste, den ser, er det nyeste, og svare med en gammel værdi som den nuværende (livetesten mod en Dexcom-MCP-server: 3 af 3
    /// forkerte svar med afkortning af enden og 3 af 3 rigtige med begyndelse og slutning). Svaret er højst length tegn plus beskeden.
    /// </summary>
    public static string ForModel(string text, int length)
    {
        if (text.Length <= length)
        {
            return text;
        }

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
}
