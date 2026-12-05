using api.Managers.Documents.Dtos;
using api.Repositories.DocumentFiles.Dtos;

namespace api.Managers.Documents;

/// <summary>
/// Titeltræet og navnesøgningen (step 62, DocumentLookup): brugeren beder om et dokument ved navn, ofte med stemmen, og talegenkendelsen skriver
/// navnet lidt forkert. At læse og eksportere bruger også et navn, der ligner, når det er sikkert. Ret, flyt og slet bruger kun den samme sti
/// (uden forskel på store og små bogstaver, mellemrum, bindestreger, tegn og endelse), fordi en forkert fil der ændrer noget. Fejlene foreslår
/// de navne, der ligner.
/// </summary>
public partial class DocumentManager
{
    public async Task<string> GetOverviewAsync(Guid userId, int maxChars, CancellationToken cancellationToken = default) =>
        DocumentLookup.Overview(await DocumentLookup.LoadAsync(userId, folders, files, cancellationToken), maxChars);

    public async Task<List<DocumentNameMatchDto>> FindAsync(Guid userId, string query, int take, CancellationToken cancellationToken = default) =>
        DocumentLookup.Find(await DocumentLookup.LoadAsync(userId, folders, files, cancellationToken), query, Math.Clamp(take, 1, 20));

    public async Task<DocumentFileResolutionDto> ResolveFileForReadingAsync(Guid userId, string query, CancellationToken cancellationToken = default) =>
        DocumentLookup.Resolve(await DocumentLookup.LoadAsync(userId, folders, files, cancellationToken), query, allowSimilar: true);

    /// <summary>
    /// Filen ud fra stien: den præcise sti (alle filtyper), ellers den samme sti eller det samme navn (Exact) og med allowSimilar også et navn,
    /// der sikkert ligner (IsGuess). Findes den ikke, er File null, og Suggestions har de navne, der ligner.
    /// </summary>
    private async Task<(DocumentFileDto? File, string Path, bool IsGuess, List<DocumentNameMatchDto> Suggestions)> LookUpFileAsync(Guid userId, string path,
        bool allowSimilar, CancellationToken cancellationToken)
    {
        if (await ResolveFileAsync(userId, path, cancellationToken) is { } found)
        {
            return (found.File, found.Path, false, []);
        }

        var resolution = DocumentLookup.Resolve(await DocumentLookup.LoadAsync(userId, folders, files, cancellationToken), path, allowSimilar);
        if (resolution.File is { } match && await files.GetByIdAsync(userId, match.FileId, cancellationToken) is { } file)
        {
            return (file, match.Path, resolution.IsGuess, []);
        }

        return (null, path, false, resolution.Suggestions);
    }

    /// <summary>Fejlen, når en fil ikke findes, med de navne, der ligner, og spørgsmålet til brugeren.</summary>
    private static string FileNotFound(string path, IReadOnlyList<DocumentNameMatchDto> suggestions) =>
        suggestions.Count == 0
            ? $"Filen {path} findes ikke. Find den med find_document, eller se alle dokumenter med list_folder uden sti."
            : $"Filen {path} findes ikke. Dokumenter, der ligner: {DocumentLookup.Paths(suggestions)}. " +
              $"Spørg brugeren, om det er et af dem: \"{DocumentLookup.Question(suggestions)}\"";
}
