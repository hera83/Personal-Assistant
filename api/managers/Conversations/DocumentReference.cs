using System.Text.RegularExpressions;

namespace api.Managers.Conversations;

/// <summary>
/// Henviser brugerens besked til dokumenter eller filer (step 43)? Assistenten slår kun op i brugerens dokumenter (RAG), når den gør, så den ikke
/// blander afsnit ind i svar, der ikke handler om dem. Brugeren henviser ved at nævne dokumenter, filer eller mapper (fx »dokumenterne«,
/// »filen«, »Dokumenthotel«), en filtype (»pdf«), en sti (»Dokumenthotel/Noter«) eller et filnavn med endelse (»Mødenoter.md«), eller ved at sige,
/// at assistenten må kigge i dem. Ord med ordgrænser, så »film«, »filter« og »dokumentation« ikke tæller. Ren hjælper uden afhængigheder.
/// </summary>
public static partial class DocumentReference
{
    /// <summary>Er der en henvisning til dokumenter eller filer i beskeden?</summary>
    public static bool Refers(string? text) => !string.IsNullOrWhiteSpace(text) && Reference().IsMatch(text);

    [GeneratedRegex(
        @"\bdokument(?:er|et|erne|ernes|ets|s|hotel(?:let|lets)?)?\b" +
        @"|\bfil(?:en|er|erne|ens|ernes)?\b" +
        @"|\bmappe(?:n|r|rne|ns|rnes)?\b" +
        @"|\b(?:pdf|docx)(?:-?fil(?:en|er|erne)?)?\b" +
        @"|\bvedhæft(?:et|ede|ning|ninger|ningen|ningerne)\b" +
        @"|\b(?:dokumenthotel|projekter|møder)/\S" +
        @"|\S\.(?:md|txt|csv|pdf|docx)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Reference();
}
