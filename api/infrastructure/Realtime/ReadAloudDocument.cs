namespace api.Infrastructure.Realtime;

/// <summary>
/// Dokumentet, der skal læses op (step 56): filen, dens sti og navn og sætningerne fra der, hvor oplæsningen starter, og fra step 59
/// dokumentets dele (afsnit, indholdsfortegnelse, tabeller, kilder og bilag), så en del kan springes over.
/// </summary>
public sealed record ReadAloudDocument(
    Guid FileId, string Path, string Name, IReadOnlyList<ReadAloudSentence> Sentences, IReadOnlyList<ReadAloudPart>? Parts = null)
{
    public IReadOnlyList<ReadAloudPart> AllParts => Parts ?? [];
}
