namespace api.Infrastructure.Realtime;

/// <summary>
/// Dokumentet, der skal læses op (step 56): filen, dens sti og navn og sætningerne fra der, hvor oplæsningen starter, og fra step 59
/// dokumentets dele (afsnit, indholdsfortegnelse, tabeller, kilder og bilag), så en del kan springes over. Skipping (step 60) er navnene på
/// det, der springes over, i bestemt form ("indholdsfortegnelsen", "tabellerne"), som kortet i chatten viser.
/// </summary>
public sealed record ReadAloudDocument(
    Guid FileId, string Path, string Name, IReadOnlyList<ReadAloudSentence> Sentences, IReadOnlyList<ReadAloudPart>? Parts = null,
    IReadOnlyList<string>? Skipping = null)
{
    public IReadOnlyList<ReadAloudPart> AllParts => Parts ?? [];

    public IReadOnlyList<string> AllSkipping => Skipping ?? [];
}
