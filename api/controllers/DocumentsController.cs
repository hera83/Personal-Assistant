using api.Data.Models;
using api.Dtos.Documents;
using api.Extensions;
using api.Infrastructure.Authentication;
using api.Infrastructure.Logging;
using api.Managers.Documents.Dtos;
using api.Managers.Documents.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

/// <summary>
/// Brugerens dokumenter (siden Dokumenter i web): mapper, filer, upload, vedhæftninger fra samtalen, papirkurv, versioner og søgning.
/// Alt gælder den bruger, kaldet sker på vegne af. Sletninger (papirkurven og sletning for altid) står i adgangsloggen.
/// </summary>
[ApiController]
[Route("[controller]/[action]")]
[Authorize(Policy = AuthorizationPolicies.UserContext)]
public class DocumentsController(IDocumentManager documentManager, ILogger<DocumentsController> logger) : ControllerBase
{
    /// <summary>Plads til filen og formularens øvrige felter.</summary>
    private const long MaxUploadRequestBytes = DocumentFileHelper.MaxUploadBytes + 1024 * 1024;

    /// <summary>Rødderne Dokumenthotel, Møder og Projekter med alle mapper. Rødderne oprettes første gang.</summary>
    [HttpGet]
    public async Task<ActionResult<GetTreeDocumentsResponseDto>> GetTree(CancellationToken cancellationToken) =>
        Ok((await documentManager.GetTreeAsync(UserContext.RequireUserId(User), cancellationToken)).ToGetTreeDocumentsResponseDto());

    /// <summary>En mappe med undermapper og filer. Uden id: Dokumenthotel.</summary>
    [HttpGet("{id:guid?}")]
    public async Task<ActionResult<GetFolderDocumentsResponseDto>> GetFolder(Guid? id, CancellationToken cancellationToken)
    {
        var folder = await documentManager.GetFolderAsync(UserContext.RequireUserId(User), id, cancellationToken);
        return folder is null ? NotFound() : Ok(folder.ToGetFolderDocumentsResponseDto());
    }

    [HttpPost]
    public async Task<ActionResult<CreateFolderDocumentsResponseDto>> CreateFolder(CreateFolderDocumentsRequestDto request, CancellationToken cancellationToken)
    {
        var result = await documentManager.CreateFolderAsync(UserContext.RequireUserId(User), request.ParentId, request.Name, cancellationToken);
        return result.IsSuccess ? StatusCode(StatusCodes.Status201Created, result.ToCreateFolderDocumentsResponseDto()) : Failure(result, nameof(request.Name));
    }

    /// <summary>Omdøber eller flytter en mappe med alt i den. Rødderne kan ikke ændres.</summary>
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<UpdateFolderDocumentsResponseDto>> UpdateFolder(Guid id, UpdateFolderDocumentsRequestDto request, CancellationToken cancellationToken)
    {
        var result = await documentManager.UpdateFolderAsync(UserContext.RequireUserId(User), id, request.ParentId, request.Name, cancellationToken);
        return result.IsSuccess ? Ok(result.ToUpdateFolderDocumentsResponseDto()) : Failure(result, nameof(request.Name));
    }

    /// <summary>Lægger mappen og alt i den i papirkurven.</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteFolder(Guid id, CancellationToken cancellationToken)
    {
        var userId = UserContext.RequireUserId(User);
        var result = await documentManager.TrashFolderAsync(userId, id, cancellationToken);
        if (!result.IsSuccess)
        {
            return Failure(result, "id");
        }

        logger.LogAudit("TrashDocumentFolder", $"DocumentFolder:{id}", UserContext.Describe(User));
        return NoContent();
    }

    /// <summary>Opretter en Markdown-fil (.md) skrevet af brugeren. Alle filer i dokumenterne er Markdown, så en anden endelse giver 400 (step 54).</summary>
    [HttpPost]
    public async Task<ActionResult<CreateFileDocumentsResponseDto>> CreateFile(CreateFileDocumentsRequestDto request, CancellationToken cancellationToken)
    {
        var result = await documentManager.CreateTextFileAsync(UserContext.RequireUserId(User), request.FolderId, request.Name, request.Content, DocumentSource.User, cancellationToken);
        return result.IsSuccess ? StatusCode(StatusCodes.Status201Created, result.ToCreateFileDocumentsResponseDto()) : Failure(result, nameof(request.Name));
    }

    /// <summary>
    /// Uploader en fil (feltet file) på højst 25 MB til mappen og laver den til Markdown (step 54): "Rapport.docx" gemmes som "Rapport.md", og
    /// originalen gemmes ikke. Svaret har convertedFrom (originalens endelse, null for en .md) og warnings (det, der ikke kom med). Typerne står
    /// i GetUploadTypes. 400 med forklaringen, når filen ikke kan laves om, og 409, når navnet med .md er taget.
    /// </summary>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxUploadRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxUploadRequestBytes)]
    public async Task<ActionResult<UploadFileDocumentsResponseDto>> UploadFile(UploadFileDocumentsRequestDto request, CancellationToken cancellationToken)
    {
        if (request.File is null)
        {
            return MissingFile();
        }

        await using var content = request.File.OpenReadStream();
        var result = await documentManager.UploadFileAsync(UserContext.RequireUserId(User), request.FolderId, request.File.ToUploadDocumentDto(content), cancellationToken);
        return result.IsSuccess ? StatusCode(StatusCodes.Status201Created, result.ToUploadFileDocumentsResponseDto()) : Failure(result, nameof(request.File));
    }

    /// <summary>
    /// Gemmer en vedhæftning fra samtalen i Dokumenthotel/Vedhæftninger som Markdown (step 54), med convertedFrom og warnings som UploadFile.
    /// Et navn, der er taget, får et nummer.
    /// </summary>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxUploadRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxUploadRequestBytes)]
    public async Task<ActionResult<AttachDocumentsResponseDto>> Attach(AttachDocumentsRequestDto request, CancellationToken cancellationToken)
    {
        if (request.File is null)
        {
            return MissingFile();
        }

        await using var content = request.File.OpenReadStream();
        var result = await documentManager.AttachAsync(UserContext.RequireUserId(User), request.File.ToUploadDocumentDto(content), cancellationToken);
        return result.IsSuccess ? StatusCode(StatusCodes.Status201Created, result.ToAttachDocumentsResponseDto()) : Failure(result, nameof(request.File));
    }

    /// <summary>
    /// De filtyper, der kan uploades og laves til Markdown (step 54): endelserne til accept på siden, den største upload og en kort tekst.
    /// Andre tekstfiler kan også uploades og bliver en kodeblok.
    /// </summary>
    [HttpGet]
    public ActionResult<GetUploadTypesDocumentsResponseDto> GetUploadTypes() => Ok(DocumentsMapper.ToGetUploadTypesDocumentsResponseDto());

    /// <summary>
    /// En fil med sti og indholdet (højst 1.000.000 tegn). conversion siger, hvad filen er lavet af, om originalen ligger som version, og hvorfor
    /// en fil ikke kunne laves om til Markdown (step 54).
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GetFileDocumentsResponseDto>> GetFile(Guid id, CancellationToken cancellationToken)
    {
        var file = await documentManager.GetFileAsync(UserContext.RequireUserId(User), id, cancellationToken);
        return file is null ? NotFound() : Ok(file.ToGetFileDocumentsResponseDto());
    }

    /// <summary>Selve filen med filens navn.</summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> DownloadFile(Guid id, CancellationToken cancellationToken)
    {
        var file = await documentManager.GetDownloadAsync(UserContext.RequireUserId(User), id, cancellationToken);
        return file is null ? NotFound() : PhysicalFile(file.AbsolutePath, file.ContentType, file.Name);
    }

    /// <summary>
    /// Et Markdown-dokument som Word (format=docx), Excel (format=xlsx) eller PDF (format=pdf) (step 55). I Excel bliver hver tabel et ark og resten
    /// af teksten arket Tekst. Eksporten gemmes ikke i dokumenterne. 404, og 400 for et ukendt format, for andre filer end .md og for et dokument over
    /// 1.000.000 tegn. Står i adgangsloggen som ExportDocument.
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, MarkdownDocxWriter.ContentType, MarkdownXlsxWriter.ContentType, MarkdownPdfWriter.ContentType)]
    public async Task<IActionResult> Export(Guid id, [FromQuery] ExportDocumentsRequestDto request, CancellationToken cancellationToken)
    {
        var result = await documentManager.ExportAsync(UserContext.RequireUserId(User), id, request.ToDocumentExportFormat(), cancellationToken);
        if (!result.IsSuccess)
        {
            return Failure(result, "id");
        }

        logger.LogAudit("ExportDocument", $"DocumentFile:{id}", UserContext.Describe(User));
        return File(result.Value!.Content, result.Value.ContentType, result.Value.FileName);
    }

    /// <summary>Et Markdown-dokument (fx en leverance) som Word (step 25). 404, og 400 for andre filer end .md og for et for langt dokument.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, MarkdownDocxWriter.ContentType)]
    public async Task<IActionResult> ExportDocx(Guid id, CancellationToken cancellationToken)
    {
        var result = await documentManager.ExportDocxAsync(UserContext.RequireUserId(User), id, cancellationToken);
        if (!result.IsSuccess)
        {
            return Failure(result, "id");
        }

        // Eksport står i adgangsloggen som referaternes (step 24).
        logger.LogAudit("ExportDocument", $"DocumentFile:{id}", UserContext.Describe(User));
        return File(result.Value!.Content, MarkdownDocxWriter.ContentType, result.Value.FileName);
    }

    /// <summary>Gemmer nyt indhold i en Markdown-fil. Det tidligere indhold bliver en version. 409, når filen er ændret siden ExpectedVersion.</summary>
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<UpdateFileContentDocumentsResponseDto>> UpdateFileContent(Guid id, UpdateFileContentDocumentsRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await documentManager.UpdateTextAsync(UserContext.RequireUserId(User), id, request.Content, request.ExpectedVersion, DocumentSource.User, cancellationToken);
        return result.IsSuccess ? Ok(result.ToUpdateFileContentDocumentsResponseDto()) : Failure(result, nameof(request.Content));
    }

    /// <summary>Omdøber eller flytter en fil. Endelsen kan ikke ændres (step 54).</summary>
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<UpdateFileDocumentsResponseDto>> UpdateFile(Guid id, UpdateFileDocumentsRequestDto request, CancellationToken cancellationToken)
    {
        var result = await documentManager.UpdateFileAsync(UserContext.RequireUserId(User), id, request.FolderId, request.Name, cancellationToken);
        return result.IsSuccess ? Ok(result.ToUpdateFileDocumentsResponseDto()) : Failure(result, nameof(request.Name));
    }

    /// <summary>Lægger filen i papirkurven.</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteFile(Guid id, CancellationToken cancellationToken)
    {
        var result = await documentManager.TrashFileAsync(UserContext.RequireUserId(User), id, cancellationToken);
        if (!result.IsSuccess)
        {
            return Failure(result, "id");
        }

        logger.LogAudit("TrashDocumentFile", $"DocumentFile:{id}", UserContext.Describe(User));
        return NoContent();
    }

    [HttpGet]
    public async Task<ActionResult<GetTrashDocumentsResponseDto>> GetTrash(CancellationToken cancellationToken) =>
        Ok((await documentManager.GetTrashAsync(UserContext.RequireUserId(User), cancellationToken)).ToGetTrashDocumentsResponseDto());

    /// <summary>Gendanner en mappe fra papirkurven med det, der blev slettet sammen med den.</summary>
    [HttpPost("{id:guid}")]
    public async Task<ActionResult<RestoreFolderDocumentsResponseDto>> RestoreFolder(Guid id, CancellationToken cancellationToken)
    {
        var result = await documentManager.RestoreFolderAsync(UserContext.RequireUserId(User), id, cancellationToken);
        return result.IsSuccess ? Ok(result.ToRestoreFolderDocumentsResponseDto()) : Failure(result, "id");
    }

    [HttpPost("{id:guid}")]
    public async Task<ActionResult<RestoreFileDocumentsResponseDto>> RestoreFile(Guid id, CancellationToken cancellationToken)
    {
        var result = await documentManager.RestoreFileAsync(UserContext.RequireUserId(User), id, cancellationToken);
        return result.IsSuccess ? Ok(result.ToRestoreFileDocumentsResponseDto()) : Failure(result, "id");
    }

    /// <summary>Sletter en mappe i papirkurven for altid med alt i den.</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> PurgeFolder(Guid id, CancellationToken cancellationToken)
    {
        if (!await documentManager.PurgeFolderAsync(UserContext.RequireUserId(User), id, cancellationToken))
        {
            return NotFound();
        }

        logger.LogAudit("PurgeDocumentFolder", $"DocumentFolder:{id}", UserContext.Describe(User));
        return NoContent();
    }

    /// <summary>Sletter en fil i papirkurven for altid med dens versioner.</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> PurgeFile(Guid id, CancellationToken cancellationToken)
    {
        if (!await documentManager.PurgeFileAsync(UserContext.RequireUserId(User), id, cancellationToken))
        {
            return NotFound();
        }

        logger.LogAudit("PurgeDocumentFile", $"DocumentFile:{id}", UserContext.Describe(User));
        return NoContent();
    }

    /// <summary>Sletter alt i papirkurven for altid.</summary>
    [HttpDelete]
    public async Task<ActionResult<EmptyTrashDocumentsResponseDto>> EmptyTrash(CancellationToken cancellationToken)
    {
        var userId = UserContext.RequireUserId(User);
        var result = await documentManager.EmptyTrashAsync(userId, cancellationToken);
        logger.LogAudit("EmptyDocumentTrash", $"User:{userId}", UserContext.Describe(User));
        return Ok(result.ToEmptyTrashDocumentsResponseDto());
    }

    /// <summary>Filens tidligere versioner, nyeste først (højst 20).</summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GetVersionsDocumentsResponseDto>> GetVersions(Guid id, CancellationToken cancellationToken)
    {
        var versions = await documentManager.GetVersionsAsync(UserContext.RequireUserId(User), id, cancellationToken);
        return versions is null ? NotFound() : Ok(versions.ToGetVersionsDocumentsResponseDto());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GetVersionDocumentsResponseDto>> GetVersion(Guid id, CancellationToken cancellationToken)
    {
        var version = await documentManager.GetVersionAsync(UserContext.RequireUserId(User), id, cancellationToken);
        return version is null ? NotFound() : Ok(version.ToGetVersionDocumentsResponseDto());
    }

    /// <summary>
    /// Gør versionen til filens indhold. Det nuværende indhold bliver selv en version. 409 for en original i et andet format end filen (fx PDF'en
    /// fra før filen blev Markdown, step 54), som kun kan ses.
    /// </summary>
    [HttpPost("{id:guid}")]
    public async Task<ActionResult<RestoreVersionDocumentsResponseDto>> RestoreVersion(Guid id, CancellationToken cancellationToken)
    {
        var result = await documentManager.RestoreVersionAsync(UserContext.RequireUserId(User), id, cancellationToken);
        return result.IsSuccess ? Ok(result.ToRestoreVersionDocumentsResponseDto()) : Failure(result, "id");
    }

    /// <summary>Søger i teksten i brugerens dokumenter (Markdown) og returnerer de bedste afsnit.</summary>
    [HttpGet]
    public async Task<ActionResult<SearchDocumentsResponseDto>> Search([FromQuery] SearchDocumentsRequestDto request, CancellationToken cancellationToken) =>
        Ok((await documentManager.SearchAsync(UserContext.RequireUserId(User), request.Query, request.Take, cancellationToken)).ToSearchDocumentsResponseDto());

    /// <summary>Et afsnit i en fil, fx en kilde fra et svar.</summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GetChunkDocumentsResponseDto>> GetChunk(Guid id, [FromQuery] int ordinal, CancellationToken cancellationToken)
    {
        var chunk = await documentManager.GetChunkAsync(UserContext.RequireUserId(User), id, ordinal, cancellationToken);
        return chunk is null ? NotFound() : Ok(chunk.ToGetChunkDocumentsResponseDto());
    }

    /// <summary>Et forventet udfald som statuskode: 404, 409 med beskeden eller 400 med beskeden på feltet (errorhandling.md regel 3).</summary>
    private ActionResult Failure<T>(DocumentResultDto<T> result, string field)
    {
        switch (result.Outcome)
        {
            case DocumentOutcome.NotFound:
                return Problem(detail: result.Error, statusCode: StatusCodes.Status404NotFound);
            case DocumentOutcome.NameExists or DocumentOutcome.VersionConflict or DocumentOutcome.OriginalFormat:
                return Problem(detail: result.Error, statusCode: StatusCodes.Status409Conflict);
            default:
                ModelState.AddModelError(field, result.Error ?? "Ugyldig forespørgsel.");
                return ValidationProblem(ModelState);
        }
    }

    private ActionResult MissingFile()
    {
        ModelState.AddModelError("File", "Vælg en fil.");
        return ValidationProblem(ModelState);
    }
}
