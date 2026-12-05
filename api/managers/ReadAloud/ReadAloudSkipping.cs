using System.Text.RegularExpressions;
using api.Managers.ReadAloud.Dtos;

namespace api.Managers.ReadAloud;

/// <summary>
/// Det, der kan springes over i en oplæsning (step 60): indholdsfortegnelser, tabeller, kildelister (med noter og fodnoter) og bilag.
/// Ren hjælper: navnene, modellen og brugeren kan bruge, spørgsmålet før oplæsningen, navnene på det, der springes over, og brugerens valg
/// i profilen. Afsnit springes aldrig over som slags.
/// </summary>
public static partial class ReadAloudSkipping
{
    /// <summary>Slagsene, der kan springes over, i den rækkefølge, de nævnes.</summary>
    public static readonly IReadOnlyList<ReadAloudPartKind> Kinds =
        [ReadAloudPartKind.TableOfContents, ReadAloudPartKind.Table, ReadAloudPartKind.References, ReadAloudPartKind.Appendix];

    /// <summary>Navnene, funktionen tager, som de nævnes for modellen.</summary>
    public const string ValidNames = "indholdsfortegnelse, tabeller, kildeliste (også noter og fodnoter) og bilag";

    private static readonly Dictionary<string, ReadAloudPartKind> Names = new(StringComparer.Ordinal)
    {
        ["indholdsfortegnelse"] = ReadAloudPartKind.TableOfContents,
        ["indholdsfortegnelsen"] = ReadAloudPartKind.TableOfContents,
        ["indholdsfortegnelser"] = ReadAloudPartKind.TableOfContents,
        ["indholdsfortegnelserne"] = ReadAloudPartKind.TableOfContents,
        ["indhold"] = ReadAloudPartKind.TableOfContents,
        ["indholdet"] = ReadAloudPartKind.TableOfContents,
        ["indholdsoversigt"] = ReadAloudPartKind.TableOfContents,
        ["indholdsoversigten"] = ReadAloudPartKind.TableOfContents,
        ["toc"] = ReadAloudPartKind.TableOfContents,
        ["contents"] = ReadAloudPartKind.TableOfContents,
        ["table of contents"] = ReadAloudPartKind.TableOfContents,
        ["tableofcontents"] = ReadAloudPartKind.TableOfContents,
        ["tabel"] = ReadAloudPartKind.Table,
        ["tabellen"] = ReadAloudPartKind.Table,
        ["tabeller"] = ReadAloudPartKind.Table,
        ["tabellerne"] = ReadAloudPartKind.Table,
        ["table"] = ReadAloudPartKind.Table,
        ["tables"] = ReadAloudPartKind.Table,
        ["kildeliste"] = ReadAloudPartKind.References,
        ["kildelisten"] = ReadAloudPartKind.References,
        ["kildelister"] = ReadAloudPartKind.References,
        ["kildelisterne"] = ReadAloudPartKind.References,
        ["kilde"] = ReadAloudPartKind.References,
        ["kilder"] = ReadAloudPartKind.References,
        ["kilderne"] = ReadAloudPartKind.References,
        ["litteratur"] = ReadAloudPartKind.References,
        ["litteraturliste"] = ReadAloudPartKind.References,
        ["litteraturlisten"] = ReadAloudPartKind.References,
        ["referencer"] = ReadAloudPartKind.References,
        ["referencerne"] = ReadAloudPartKind.References,
        ["referenceliste"] = ReadAloudPartKind.References,
        ["bibliografi"] = ReadAloudPartKind.References,
        ["noter"] = ReadAloudPartKind.References,
        ["noterne"] = ReadAloudPartKind.References,
        ["fodnoter"] = ReadAloudPartKind.References,
        ["fodnoterne"] = ReadAloudPartKind.References,
        ["slutnoter"] = ReadAloudPartKind.References,
        ["references"] = ReadAloudPartKind.References,
        ["reference"] = ReadAloudPartKind.References,
        ["sources"] = ReadAloudPartKind.References,
        ["bibliography"] = ReadAloudPartKind.References,
        ["notes"] = ReadAloudPartKind.References,
        ["footnotes"] = ReadAloudPartKind.References,
        ["endnotes"] = ReadAloudPartKind.References,
        ["bilag"] = ReadAloudPartKind.Appendix,
        ["bilaget"] = ReadAloudPartKind.Appendix,
        ["bilagene"] = ReadAloudPartKind.Appendix,
        ["appendiks"] = ReadAloudPartKind.Appendix,
        ["appendix"] = ReadAloudPartKind.Appendix,
        ["appendices"] = ReadAloudPartKind.Appendix,
        ["appendixes"] = ReadAloudPartKind.Appendix
    };

    /// <summary>Ord, der betyder "intet": de ignoreres, så ["ingen"] er det samme som en tom liste.</summary>
    private static readonly HashSet<string> Nothing =
        ["ingen", "intet", "ikke noget", "ingenting", "nej", "none", "nothing", "no", "-"];

    /// <summary>
    /// Navnene fra modellen som slags (uden dubletter). Et navn må også være flere adskilt af komma, semikolon eller "og". unknown er de
    /// navne, der ikke kendes. Tom tekst og "ingen" ignoreres.
    /// </summary>
    public static List<ReadAloudPartKind> Parse(IEnumerable<string>? names, out List<string> unknown)
    {
        unknown = [];
        var kinds = new List<ReadAloudPartKind>();
        foreach (var name in (names ?? []).SelectMany(x => Separator().Split(x ?? string.Empty)))
        {
            var key = string.Join(' ', name.Trim().Trim('.', '"', '\'', '!', '?').ToLowerInvariant()
                .Split(' ', StringSplitOptions.RemoveEmptyEntries));
            if (key.Length == 0 || Nothing.Contains(key))
            {
                continue;
            }

            // Enum-navnene ("table") må også bruges, men ikke tal ("2"), som Enum.TryParse ellers tager som en slags.
            if (Names.TryGetValue(key, out var kind) || char.IsLetter(key[0]) && Enum.TryParse(key, ignoreCase: true, out kind) && Kinds.Contains(kind))
            {
                if (!kinds.Contains(kind))
                {
                    kinds.Add(kind);
                }
            }
            else
            {
                unknown.Add(name.Trim());
            }
        }

        return kinds;
    }

    /// <summary>Slagsene, der kan springes over, og som findes blandt delene, i den faste rækkefølge.</summary>
    public static List<ReadAloudPartKind> Present(IEnumerable<ReadAloudPartDto> parts)
    {
        var kinds = parts.Select(x => x.Kind).ToHashSet();
        return [.. Kinds.Where(kinds.Contains)];
    }

    /// <summary>Brugerens valg for slagsen i profilen, eller null.</summary>
    public static ReadAloudChoice? Get(ReadAloudProfileChoices choices, ReadAloudPartKind kind) => kind switch
    {
        ReadAloudPartKind.TableOfContents => choices.TableOfContents,
        ReadAloudPartKind.Table => choices.Tables,
        ReadAloudPartKind.References => choices.References,
        ReadAloudPartKind.Appendix => choices.Appendices,
        _ => null
    };

    public static void Set(ReadAloudProfileChoices choices, ReadAloudPartKind kind, ReadAloudChoice choice)
    {
        switch (kind)
        {
            case ReadAloudPartKind.TableOfContents:
                choices.TableOfContents = choice;
                break;
            case ReadAloudPartKind.Table:
                choices.Tables = choice;
                break;
            case ReadAloudPartKind.References:
                choices.References = choice;
                break;
            case ReadAloudPartKind.Appendix:
                choices.Appendices = choice;
                break;
        }
    }

    /// <summary>
    /// Spørgsmålet før oplæsningen, der kun nævner det, dokumentet har: "Dokumentet har en indholdsfortegnelse og 2 tabeller. Skal jeg springe
    /// nogen af dem over?". Har brugeren svaret før, siger det også, hvad der skete sidst.
    /// </summary>
    public static string Question(IReadOnlyList<ReadAloudPartDto> parts, ReadAloudProfileChoices? choices)
    {
        var kinds = Present(parts);
        var question = $"Dokumentet har {Join([.. kinds.Select(x => Indefinite(x, parts))])}.";
        if (choices is not null)
        {
            var skipped = kinds.Where(x => Get(choices, x) == ReadAloudChoice.Skip).Select(x => Definite(x, parts)).ToList();
            var read = kinds.Where(x => Get(choices, x) == ReadAloudChoice.Read).Select(x => Definite(x, parts)).ToList();
            question += (skipped.Count, read.Count) switch
            {
                ( > 0, > 0) => $" Sidst sprang jeg {Join(skipped)} over og læste {Join(read)} op.",
                ( > 0, _) => $" Sidst sprang jeg {Join(skipped)} over.",
                (_, > 0) => $" Sidst læste jeg {Join(read)} op.",
                _ => string.Empty
            };
        }

        return question + (kinds.Count == 1 ? $" Skal jeg springe {Definite(kinds[0], parts)} over?" : " Skal jeg springe nogen af dem over?");
    }

    /// <summary>Navnet på det, der springes over, i bestemt form, til kortet og modellen: "indholdsfortegnelsen", "tabellerne", "bilaget".</summary>
    public static string Definite(ReadAloudPartKind kind, IReadOnlyList<ReadAloudPartDto> parts)
    {
        var count = parts.Count(x => x.Kind == kind);
        return kind switch
        {
            ReadAloudPartKind.TableOfContents => count > 1 ? "indholdsfortegnelserne" : "indholdsfortegnelsen",
            ReadAloudPartKind.Table => count > 1 ? "tabellerne" : "tabellen",
            ReadAloudPartKind.References => ReferenceLists(parts) switch
            {
                0 => "fodnoterne",
                1 => "kildelisten",
                _ => "kildelisterne"
            },
            ReadAloudPartKind.Appendix => count > 1 ? "bilagene" : "bilaget",
            _ => string.Empty
        };
    }

    /// <summary>Det, dokumentet har, i ubestemt form med antal: "en indholdsfortegnelse", "2 tabeller", "et bilag".</summary>
    public static string Indefinite(ReadAloudPartKind kind, IReadOnlyList<ReadAloudPartDto> parts)
    {
        var count = parts.Count(x => x.Kind == kind);
        return kind switch
        {
            ReadAloudPartKind.TableOfContents => count > 1 ? $"{count} indholdsfortegnelser" : "en indholdsfortegnelse",
            ReadAloudPartKind.Table => count > 1 ? $"{count} tabeller" : "en tabel",
            ReadAloudPartKind.References => ReferenceLists(parts) switch
            {
                0 => "fodnoter",
                1 => "en kildeliste",
                var lists => $"{lists} kildelister"
            },
            ReadAloudPartKind.Appendix => count > 1 ? $"{count} bilag" : "et bilag",
            _ => string.Empty
        };
    }

    /// <summary>"A", "A og B" og "A, B og C".</summary>
    public static string Join(IReadOnlyList<string> items) => items.Count switch
    {
        0 => string.Empty,
        1 => items[0],
        _ => string.Join(", ", items.Take(items.Count - 1)) + " og " + items[^1]
    };

    /// <summary>Kildelister, der ikke kun er fodnoter.</summary>
    private static int ReferenceLists(IReadOnlyList<ReadAloudPartDto> parts) =>
        parts.Count(x => x.Kind == ReadAloudPartKind.References && x.Title != ReadAloudText.FootnotesTitle);

    [GeneratedRegex(@"\s*(?:[,;/&+]|\bog\b|\band\b)\s*", RegexOptions.IgnoreCase)]
    private static partial Regex Separator();
}
