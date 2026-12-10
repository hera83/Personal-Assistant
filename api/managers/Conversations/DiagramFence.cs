using api.Tools.Diagram;

namespace api.Managers.Conversations;

/// <summary>
/// Kode til et procesdiagram i et svar, der streames (step 101). Brugeren bad om »et diagram over hvordan man …«, og modellen skrev Mermaid-koden som tekst i chatten
/// i stedet for at kalde Vis procesdiagram. Et svar uden værktøjer streames ord for ord, så koden var allerede vist, før nogen kunne gøre den til et diagram.
/// <see cref="HoldFrom"/> siger, hvor i teksten en kodeblok med et diagram kan være begyndt, så samtalen holder den tilbage, til svaret er slut, og så kan gøre
/// koden til et kald af Vis procesdiagram (<see cref="DiagramDraft.FromText"/>). Er det ikke et diagram, vises teksten som den er, kun senere. Ren hjælper.
/// </summary>
public static class DiagramFence
{
    private const string Fence = "```";

    /// <summary>
    /// Det sted i teksten (indtil nu), hvor en kodeblok med et diagram kan være begyndt, eller -1, når alt kan vises: en blok med sproget mermaid, en blok uden sprog, hvis
    /// første linje er (eller kan blive) en slags diagram, en blok, der ikke har fået sproget eller første linje skrevet færdig endnu, og begyndelsen af en afgrænsning (en eller to
    /// accenter i slutningen). Blokke med et andet sprog (python, json …) og blokke, der begynder med andet end et diagram, tæller ikke og vises som altid.
    /// </summary>
    public static int HoldFrom(string text)
    {
        var position = 0;
        while (position < text.Length)
        {
            var open = text.IndexOf(Fence, position, StringComparison.Ordinal);
            if (open < 0)
            {
                // Begyndelsen af en afgrænsning i slutningen af teksten (`` eller `) kan blive til en, når næste stykke kommer.
                var tail = 0;
                while (tail < 2 && text.Length - tail - 1 >= position && text[text.Length - tail - 1] == '`')
                {
                    tail++;
                }

                return tail > 0 ? text.Length - tail : -1;
            }

            var headerEnd = text.IndexOf('\n', open + Fence.Length);
            if (headerEnd < 0)
            {
                // Sproget er ikke skrevet færdigt: ```, ```m, ```merm …
                var language = text[(open + Fence.Length)..].Trim();
                return language.Length == 0 || "mermaid".StartsWith(language, StringComparison.OrdinalIgnoreCase) ? open : -1;
            }

            var label = text[(open + Fence.Length)..headerEnd].Trim();
            if (string.Equals(label, "mermaid", StringComparison.OrdinalIgnoreCase))
            {
                return open;
            }

            if (label.Length == 0 && !FirstLineIsNotDiagram(text, headerEnd + 1))
            {
                return open;
            }

            // Ikke et diagram: videre til efter blokkens slutning. En blok, der ikke er lukket endnu, er kode resten af teksten.
            var close = text.IndexOf(Fence, headerEnd + 1, StringComparison.Ordinal);
            if (close < 0)
            {
                return -1;
            }

            position = close + Fence.Length;
        }

        return -1;
    }

    /// <summary>
    /// Om den første linje i en blok uden sprog er skrevet, og er noget andet end et diagram. Er den ikke skrevet færdig, og kan den blive et diagram, er svaret nej, så
    /// teksten holdes tilbage lidt endnu. Kommentarer (<c>%%</c>) springes over som i <see cref="DiagramDraft"/>.
    /// </summary>
    private static bool FirstLineIsNotDiagram(string text, int start)
    {
        var position = start;
        while (true)
        {
            while (position < text.Length && char.IsWhiteSpace(text[position]))
            {
                position++;
            }

            if (position >= text.Length)
            {
                return false;
            }

            var lineEnd = text.IndexOf('\n', position);
            if (lineEnd < 0)
            {
                return !DiagramBuilder.CouldStart(text[position..]);
            }

            var line = text[position..lineEnd];
            if (line.TrimStart().StartsWith("%%", StringComparison.Ordinal))
            {
                position = lineEnd + 1;
                continue;
            }

            return !DiagramBuilder.IsKnownStart(line);
        }
    }
}
