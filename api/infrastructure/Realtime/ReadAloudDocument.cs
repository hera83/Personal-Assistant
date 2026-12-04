namespace api.Infrastructure.Realtime;

/// <summary>Dokumentet, der skal læses op (step 56): filen, dens sti og navn og sætningerne fra der, hvor oplæsningen starter.</summary>
public sealed record ReadAloudDocument(Guid FileId, string Path, string Name, IReadOnlyList<ReadAloudSentence> Sentences);
