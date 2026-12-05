using api.Data.Models;
using api.Repositories.DocumentFiles.Dtos;

namespace api.Repositories.DocumentFiles.Interfaces;

/// <summary>Filerne i brugernes dokumenter: rækkerne, filerne på disken, versionerne og filernes del af papirkurven (Documents/DocumentFiles.md).</summary>
public interface IDocumentFileRepository
{
    Task<DocumentFileDto?> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    Task<DocumentFileDto?> GetInTrashAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    Task<List<DocumentFileDto>> GetByIdsAsync(Guid userId, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);

    Task<List<DocumentFileDto>> GetInFolderAsync(Guid userId, Guid folderId, CancellationToken cancellationToken = default);

    /// <summary>Id, mappe og navn for alle brugerens filer uden for papirkurven, uden indhold (step 62: titeltræet og navnesøgningen).</summary>
    Task<List<DocumentFileNameDto>> GetNamesAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<DocumentFileDto> CreateAsync(Guid userId, CreateDocumentFileDto dto, CancellationToken cancellationToken = default);

    Task<DocumentFileDto?> UpdateContentAsync(Guid userId, Guid id, UpdateDocumentFileContentDto dto, CancellationToken cancellationToken = default);

    Task<DocumentFileDto?> UpdateAsync(Guid userId, Guid id, Guid folderId, string name, string contentType, CancellationToken cancellationToken = default);

    Task<DocumentFileContentDto?> GetContentAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    Task<DocumentTextDto?> ReadTextAsync(Guid userId, Guid id, int maxChars, CancellationToken cancellationToken = default);

    Task<bool> TrashAsync(Guid userId, Guid id, DateTime deletedAt, CancellationToken cancellationToken = default);

    Task<int> TrashInFoldersAsync(Guid userId, IReadOnlyCollection<Guid> folderIds, Guid trashedWithId, DateTime deletedAt, CancellationToken cancellationToken = default);

    Task<DocumentFileDto?> RestoreAsync(Guid userId, Guid id, Guid folderId, CancellationToken cancellationToken = default);

    Task<int> RestoreTrashedWithAsync(Guid userId, Guid trashedWithId, CancellationToken cancellationToken = default);

    Task<List<DocumentFileDto>> GetTrashAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<List<DocumentFileDto>> GetExpiredTrashAsync(DateTime deletedBefore, int take, CancellationToken cancellationToken = default);

    Task<int> PurgeAsync(Guid userId, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);

    Task<int> PurgeInFoldersAsync(Guid userId, IReadOnlyCollection<Guid> folderIds, CancellationToken cancellationToken = default);

    Task<List<DocumentFileVersionDto>?> GetVersionsAsync(Guid userId, Guid fileId, CancellationToken cancellationToken = default);

    Task<DocumentFileVersionDto?> GetVersionAsync(Guid userId, Guid versionId, CancellationToken cancellationToken = default);

    Task<DocumentTextDto?> ReadVersionTextAsync(Guid userId, Guid versionId, int maxChars, CancellationToken cancellationToken = default);

    Task<DocumentFileDto?> RestoreVersionAsync(Guid userId, Guid versionId, DocumentSource contentSource, CancellationToken cancellationToken = default);

    /// <summary>Hvordan filen blev Markdown, eller hvorfor den ikke kunne (step 54). null, når filen ikke er lavet om.</summary>
    Task<DocumentFileConversionDto?> GetConversionAsync(Guid userId, Guid fileId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Filer på tværs af brugere, der ikke er Markdown (step 54): alle undtagen .md og mødelyd (.ogg), også i papirkurven, og ikke en version,
    /// der allerede er fejlet. De ældste først.
    /// </summary>
    Task<List<MarkdownMigrationFileDto>> GetMarkdownMigrationCandidatesAsync(int take, CancellationToken cancellationToken = default);

    /// <summary>
    /// Laver en eksisterende fil om til Markdown i ét hug (step 54): originalen bliver en version med sin egen type, filen får Markdown og
    /// det nye navn og skal indekseres igen. null, når filen ikke findes, eller versionen er en anden end ExpectedVersion.
    /// </summary>
    Task<DocumentFileDto?> ConvertToMarkdownAsync(ConvertDocumentFileDto dto, CancellationToken cancellationToken = default);

    /// <summary>Gemmer, at filens version ikke kunne laves om til Markdown, og hvorfor (step 54). false, når filen ikke findes.</summary>
    Task<bool> MarkConversionFailedAsync(Guid userId, Guid fileId, int version, string convertedFrom, string error, CancellationToken cancellationToken = default);

    Task<List<PendingIndexFileDto>> GetPendingIndexAsync(int take, CancellationToken cancellationToken = default);

    Task<bool> SetIndexStateAsync(Guid id, int version, DocumentIndexState state, CancellationToken cancellationToken = default);

    Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Mødeoptagelser (step 15): stien til en ny fil i DocumentFiles/ med endelsen, som optagelsen skriver til, mens mødet varer.
    /// Filen får sin række med CompleteRecordingAsync, når optagelsen stopper.
    /// </summary>
    DocumentRecordingDto BeginRecording(string extension);

    /// <summary>
    /// Giver en færdig optagelse sin række i mappen med filens størrelse. Har filen allerede sin række, gives den (én række pr. fil).
    /// null, hvis filen ikke findes.
    /// </summary>
    Task<DocumentFileDto?> CompleteRecordingAsync(Guid userId, CompleteDocumentRecordingDto dto, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sletter en optagelse, der aldrig fik sin række (fx når mødet slettes, før en afbrudt optagelse er afsluttet). false, hvis stien
    /// ikke er en optagelse, eller filen har en række (så hører den til dokumenterne og papirkurven).
    /// </summary>
    Task<bool> DeleteRecordingAsync(string relativePath, CancellationToken cancellationToken = default);
}
