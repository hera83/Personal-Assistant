using api.Data.Models;
using api.Extensions;
using api.Managers.Documents.Dtos;
using api.Repositories.DocumentFiles.Dtos;
using api.Repositories.DocumentFolders;

namespace api.Managers.Documents;

/// <summary>Versioner: de tidligere indhold af en fil (højst 20), som kan ses og gendannes. Gendannelse gør det nuværende indhold til en version.</summary>
public partial class DocumentManager
{
    public async Task<DocumentVersionsDto?> GetVersionsAsync(Guid userId, Guid fileId, CancellationToken cancellationToken = default)
    {
        var file = await files.GetByIdAsync(userId, fileId, cancellationToken);
        var versions = file is null ? null : await files.GetVersionsAsync(userId, fileId, cancellationToken);
        return file is null || versions is null
            ? null
            : new DocumentVersionsDto
            {
                File = file,
                Path = DocumentPath.Combine(await FolderPathAsync(userId, file.FolderId, cancellationToken), file.Name),
                Versions = versions
            };
    }

    public async Task<DocumentVersionViewDto?> GetVersionAsync(Guid userId, Guid versionId, CancellationToken cancellationToken = default)
    {
        var version = await files.GetVersionAsync(userId, versionId, cancellationToken);
        var file = version is null ? null : await files.GetByIdAsync(userId, version.DocumentFileId, cancellationToken);
        if (version is null || file is null)
        {
            return null;
        }

        // En original i PDF eller DOCX fra migrationen (step 54) vises med den tekst, der kan læses ud af den.
        var isText = DocumentFileHelper.CanReadText(version.ContentType);
        var text = isText ? await files.ReadVersionTextAsync(userId, versionId, MaxViewChars, cancellationToken) : null;
        return new DocumentVersionViewDto
        {
            Version = version,
            File = file,
            Path = DocumentPath.Combine(await FolderPathAsync(userId, file.FolderId, cancellationToken), file.Name),
            IsText = isText,
            Text = text?.Text,
            TextTruncated = text?.Truncated ?? false
        };
    }

    public async Task<DocumentResultDto<DocumentFileDto>> RestoreVersionAsync(Guid userId, Guid versionId, CancellationToken cancellationToken = default)
    {
        // En version i et andet format end filen (originalen fra før filen blev Markdown, step 54) kan kun ses, så filen altid er Markdown.
        var version = await files.GetVersionAsync(userId, versionId, cancellationToken);
        var file = version is null ? null : await files.GetByIdAsync(userId, version.DocumentFileId, cancellationToken);
        if (version is null || file is null)
        {
            return NotFound<DocumentFileDto>("Versionen");
        }

        if (!string.Equals(version.ContentType, file.ContentType, StringComparison.OrdinalIgnoreCase))
        {
            return DocumentResultDto<DocumentFileDto>.Fail(DocumentOutcome.OriginalFormat,
                "Versionen er en original i et andet format end Markdown og kan ikke gendannes. Den kan kun ses.");
        }

        var restored = await files.RestoreVersionAsync(userId, versionId, DocumentSource.User, cancellationToken);
        return restored is null
            ? NotFound<DocumentFileDto>("Versionen")
            : DocumentResultDto<DocumentFileDto>.Success(restored, DocumentPath.Combine(await FolderPathAsync(userId, restored.FolderId, cancellationToken), restored.Name));
    }
}
