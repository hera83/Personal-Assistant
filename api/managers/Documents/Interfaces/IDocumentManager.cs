using api.Data.Models;
using api.Managers.Documents.Dtos;
using api.Repositories.DocumentChunks.Dtos;
using api.Repositories.DocumentFiles.Dtos;
using api.Repositories.DocumentFolders.Dtos;

namespace api.Managers.Documents.Interfaces;

/// <summary>
/// Brugerens dokumenter på tværs af mapper og filer: siden Dokumenter og filværktøjerne (Documents/Documents.md).
/// Alle metoder gælder kun brugerens egne mapper og filer.
/// </summary>
public interface IDocumentManager
{
    Task<List<DocumentTreeNodeDto>> GetTreeAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<DocumentFolderViewDto?> GetFolderAsync(Guid userId, Guid? folderId, CancellationToken cancellationToken = default);

    Task<DocumentFolderViewDto?> GetFolderByPathAsync(Guid userId, string path, CancellationToken cancellationToken = default);

    Task<DocumentFileViewDto?> GetFileAsync(Guid userId, Guid fileId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Et stykke af en fils tekst ud fra stien eller bare navnet. Findes stien ikke, bruges et navn, der sikkert ligner (step 62, MatchedFrom), og
    /// ellers er Error en besked med de navne, der ligner. NotText, når filen ingen tekst har.
    /// </summary>
    Task<DocumentResultDto<DocumentTextSegmentDto>> ReadTextAtPathAsync(Guid userId, string path, int offset, int length, CancellationToken cancellationToken = default);

    /// <summary>
    /// Titeltræet (step 62): mapperne og Markdown-dokumenterne under Dokumenthotel, Møder og Projekter som en indrykket tekst på højst maxChars
    /// tegn uden papirkurven og uden indhold. Er der for mange, vises de nyeste dokumenter i hver mappe og antallet af de andre.
    /// </summary>
    Task<string> GetOverviewAsync(Guid userId, int maxChars, CancellationToken cancellationToken = default);

    /// <summary>De Markdown-dokumenter, hvis navn passer til eller ligner query, det bedste først (step 62, DocumentLookup.Find).</summary>
    Task<List<DocumentNameMatchDto>> FindAsync(Guid userId, string query, int take, CancellationToken cancellationToken = default);

    /// <summary>
    /// Den fil, en sti eller et navn fører til (step 62): den samme sti eller det samme navn (Exact), et navn, der sikkert ligner (Sure), eller
    /// forslag.
    /// </summary>
    Task<DocumentFileResolutionDto> ResolveFileForReadingAsync(Guid userId, string query, CancellationToken cancellationToken = default);

    Task<DocumentFileContentDto?> GetDownloadAsync(Guid userId, Guid fileId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Et Markdown-dokument som Word, Excel eller PDF (step 55) med filnavnet og indholdstypen. NotFound, NotText for andre filer end .md og TooLarge
    /// over MaxViewChars. Eksporten gemmes ikke.
    /// </summary>
    Task<DocumentResultDto<DocumentExportDto>> ExportAsync(Guid userId, Guid fileId, DocumentExportFormat format, CancellationToken cancellationToken = default);

    /// <summary>Et Markdown-dokument (fx en leverance) som Word (step 25). Samme som ExportAsync med Docx.</summary>
    Task<DocumentResultDto<DocumentDocxDto>> ExportDocxAsync(Guid userId, Guid fileId, CancellationToken cancellationToken = default);

    Task<DocumentChunkDto?> GetChunkAsync(Guid userId, Guid fileId, int ordinal, CancellationToken cancellationToken = default);

    Task<List<DocumentSearchHitDto>> SearchAsync(Guid userId, string query, int take, CancellationToken cancellationToken = default);

    Task<DocumentResultDto<DocumentFolderDto>> CreateFolderAsync(Guid userId, Guid parentId, string name, CancellationToken cancellationToken = default);

    Task<DocumentResultDto<DocumentFolderDto>> UpdateFolderAsync(Guid userId, Guid id, Guid parentId, string name, CancellationToken cancellationToken = default);

    Task<DocumentResultDto<bool>> TrashFolderAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    Task<DocumentResultDto<DocumentFileDto>> CreateTextFileAsync(Guid userId, Guid folderId, string name, string content, DocumentSource source, CancellationToken cancellationToken = default);

    Task<DocumentResultDto<DocumentFileDto>> UploadFileAsync(Guid userId, Guid folderId, UploadDocumentDto upload, CancellationToken cancellationToken = default);

    Task<DocumentResultDto<DocumentFileDto>> AttachAsync(Guid userId, UploadDocumentDto upload, CancellationToken cancellationToken = default);

    Task<DocumentResultDto<DocumentFileDto>> UpdateTextAsync(Guid userId, Guid fileId, string content, int? expectedVersion, DocumentSource source, CancellationToken cancellationToken = default);

    Task<DocumentResultDto<DocumentFileDto>> UpdateFileAsync(Guid userId, Guid id, Guid folderId, string name, CancellationToken cancellationToken = default);

    Task<DocumentResultDto<bool>> TrashFileAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    Task<DocumentTrashDto> GetTrashAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<DocumentResultDto<DocumentFolderDto>> RestoreFolderAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    Task<DocumentResultDto<DocumentFileDto>> RestoreFileAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    Task<bool> PurgeFolderAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    Task<bool> PurgeFileAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    Task<EmptyTrashResultDto> EmptyTrashAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<EmptyTrashResultDto> PurgeExpiredTrashAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Laver op til take filer, der ikke er Markdown, om til Markdown på tværs af brugere (step 54, DocumentMarkdownMigrationWorker). Originalen
    /// bliver en version. En fil, der ikke kan laves om, får fejlen gemt og prøves ikke igen. Mødelyd (.ogg) røres ikke.
    /// </summary>
    Task<MarkdownMigrationResultDto> MigrateToMarkdownAsync(int take, CancellationToken cancellationToken = default);

    Task<DocumentVersionsDto?> GetVersionsAsync(Guid userId, Guid fileId, CancellationToken cancellationToken = default);

    Task<DocumentVersionViewDto?> GetVersionAsync(Guid userId, Guid versionId, CancellationToken cancellationToken = default);

    Task<DocumentResultDto<DocumentFileDto>> RestoreVersionAsync(Guid userId, Guid versionId, CancellationToken cancellationToken = default);

    Task<DocumentResultDto<DocumentFolderDto>> CreateFolderAtPathAsync(Guid userId, string path, CancellationToken cancellationToken = default);

    Task<DocumentResultDto<DocumentFileDto>> CreateFileAtPathAsync(Guid userId, string path, string content, DocumentSource source, CancellationToken cancellationToken = default);

    /// <summary>Den sti, en ny fil eller mappe får med rettelserne fra step 63, uden at oprette noget (bekræftelseskortet).</summary>
    Task<string> PreviewNewPathAsync(Guid userId, string path, bool isFile, CancellationToken cancellationToken = default);

    Task<DocumentResultDto<DocumentFileDto>> EditFileAtPathAsync(Guid userId, string path, string? content, string? find, string? replace, DocumentSource source, CancellationToken cancellationToken = default);

    Task<DocumentResultDto<DocumentFileDto>> MoveFileAtPathAsync(Guid userId, string path, string newPath, CancellationToken cancellationToken = default);

    Task<DocumentResultDto<DocumentFolderDto>> MoveFolderAtPathAsync(Guid userId, string path, string newPath, CancellationToken cancellationToken = default);

    Task<DocumentResultDto<bool>> TrashFileAtPathAsync(Guid userId, string path, CancellationToken cancellationToken = default);

    Task<DocumentResultDto<bool>> TrashFolderAtPathAsync(Guid userId, string path, CancellationToken cancellationToken = default);

    /// <summary>
    /// Tjekker, at dokumentet på stien kan eksporteres (step 55, export_document): filens id og navnet på eksporten, og stien i Path. Samme udfald som
    /// ExportAsync. Selve eksporten laves først, når linket åbnes.
    /// </summary>
    Task<DocumentResultDto<DocumentExportTargetDto>> GetExportTargetAtPathAsync(Guid userId, string path, DocumentExportFormat format,
        CancellationToken cancellationToken = default);
}
