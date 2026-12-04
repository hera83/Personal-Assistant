namespace api.Extensions;

/// <summary>En blok i et Markdown-dokument (<see cref="MarkdownReader.Read"/>). Hvilke felter der er sat, afhænger af <see cref="Kind"/>.</summary>
public sealed class MarkdownBlock
{
    public MarkdownBlockKind Kind { get; init; }

    /// <summary>Heading: 1-6. ListItem: niveauet 0-8 (to mellemrums indrykning pr. niveau).</summary>
    public int Level { get; init; }

    /// <summary>
    /// Heading og Quote: teksten med Markdown-formatering. ListItem: teksten efter afkrydsningsfeltet med linjerne, der er rykket ind under punktet
    /// (ikke trimmet. Brug Trim, hvis teksten skal stå alene).
    /// </summary>
    public string Text { get; init; } = string.Empty;

    /// <summary>ListItem med afkrydsningsfelt ([ ] eller [x]): om det er krydset af. null for et almindeligt punkt.</summary>
    public bool? Checked { get; init; }

    /// <summary>ListItem i en nummereret liste: listens nummer i dokumentet (0, 1, 2 …). null for et punkt i en punktliste.</summary>
    public int? ListId { get; init; }

    /// <summary>ListItem i en nummereret liste: punktets nummer på sit niveau (begynder ved 1 og igen, når et højere niveau har fået et punkt).</summary>
    public int Number { get; init; }

    /// <summary>Paragraph: linjerne i afsnittet.</summary>
    public List<MarkdownLine> Lines { get; init; } = [];

    /// <summary>CodeBlock: linjerne, som de står (tabulator som fire mellemrum).</summary>
    public List<string> CodeLines { get; init; } = [];

    /// <summary>Table: overskriftsrækkens celler.</summary>
    public List<string> Header { get; init; } = [];

    /// <summary>Table: de øvrige rækker. En række kan have færre eller flere celler end overskriften.</summary>
    public List<List<string>> Rows { get; init; } = [];
}
