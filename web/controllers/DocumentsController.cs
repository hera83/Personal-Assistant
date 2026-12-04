using Microsoft.AspNetCore.Mvc;
using web.Extensions;
using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Interfaces;
using web.ViewModels.Documents;

namespace web.Controllers;

/// <summary>
/// Dokumenter: brugerens mapper og filer i Dokumenthotel, Møder og Projekter med upload, editor, papirkurv, versioner og søgning.
/// Alt ligger i api og gælder den indloggede bruger. Ændringer sker kun med POST og svarer med en omdirigering (Post/Redirect/Get).
/// Attach er JSON til vedhæftninger fra siden Assistent (js/assistant.js).
/// </summary>
public class DocumentsController(IAssistantApiService assistantApi) : Controller
{
    private const string MessageKey = "Documents.Message";
    private const string ErrorKey = "Documents.Error";

    [HttpGet]
    public async Task<IActionResult> Index(Guid? id, CancellationToken cancellationToken)
    {
        var folder = await assistantApi.GetDocumentFolderAsync(id, cancellationToken);
        if (folder.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        var tree = Value(await assistantApi.GetDocumentTreeAsync(cancellationToken));

        // Listen over det, der kan uploades, kommer fra api (step 54). Uden den tager feltet alle filer, og api tjekker filen.
        var uploadTypes = await assistantApi.GetDocumentUploadTypesAsync(cancellationToken);
        return View(Value(folder).ToIndexDocumentsViewModel(tree, uploadTypes.IsSuccess ? uploadTypes.Value : null,
            TempData[MessageKey] as string, TempData[ErrorKey] as string));
    }

    [HttpPost]
    public async Task<IActionResult> CreateFolder(Guid id, string? name, CancellationToken cancellationToken)
    {
        var result = await assistantApi.CreateDocumentFolderAsync(DocumentsViewModelMapper.ToCreateDocumentFolderRequestDto(id, name?.Trim() ?? string.Empty), cancellationToken);
        Report(result, result.IsSuccess ? $"Mappen {result.Value?.Folder.Name} er oprettet." : null);
        return RedirectToAction(nameof(Index), new { id });
    }

    /// <summary>
    /// Uploader en fil til mappen. api laver den til Markdown (step 54), og beskeden siger, hvad der skete. Her tjekkes kun, at der er en fil,
    /// og størrelsen, for en hurtig besked. Typen og indholdet tjekker api.
    /// </summary>
    [HttpPost]
    [RequestSizeLimit(DocumentsViewModelMapper.MaxUploadBytes + 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = DocumentsViewModelMapper.MaxUploadBytes + 1024 * 1024)]
    public async Task<IActionResult> Upload(Guid id, IFormFile? file, CancellationToken cancellationToken)
    {
        var error = CheckUpload(file);
        if (error is not null)
        {
            TempData[ErrorKey] = error;
            return RedirectToAction(nameof(Index), new { id });
        }

        await using var content = file!.OpenReadStream();
        var result = await assistantApi.UploadDocumentAsync(id, content, file.FileName, file.ContentType, cancellationToken);
        Report(result, result.IsSuccess ? result.Value!.UploadMessage(file.FileName) : null);
        return RedirectToAction(nameof(Index), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> New(Guid id, CancellationToken cancellationToken)
    {
        var folder = await assistantApi.GetDocumentFolderAsync(id, cancellationToken);
        return folder.Outcome == ApiOutcome.NotFound ? NotFound() : View(Value(folder).ToNewDocumentsViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> New(NewDocumentsViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await assistantApi.CreateDocumentFileAsync(model.ToCreateDocumentFileRequestDto(), cancellationToken);
        if (!result.IsSuccess)
        {
            AddErrors(result, nameof(model.Name), nameof(model.Content));
            return View(model);
        }

        TempData[MessageKey] = "Filen er oprettet.";
        return RedirectToAction(nameof(File), new { id = result.Value!.File.Id });
    }

    /// <summary>En fil. Med afsnit (fra en kilde i et svar) vises afsnittet øverst.</summary>
    [HttpGet]
    public async Task<IActionResult> File(Guid id, int? afsnit, CancellationToken cancellationToken)
    {
        var file = await assistantApi.GetDocumentFileAsync(id, cancellationToken);
        if (file.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        var chunk = afsnit is { } ordinal ? await assistantApi.GetDocumentChunkAsync(id, ordinal, cancellationToken) : null;
        return View(Value(file).ToFileDocumentsViewModel(chunk?.IsSuccess == true ? chunk.Value : null, TempData[MessageKey] as string, TempData[ErrorKey] as string));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var file = await assistantApi.GetDocumentFileAsync(id, cancellationToken);
        if (file.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        var value = Value(file);
        return value.IsText && !value.TextTruncated ? View(value.ToEditDocumentsViewModel()) : RedirectToAction(nameof(File), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(Guid id, EditDocumentsViewModel model, CancellationToken cancellationToken)
    {
        var file = await assistantApi.GetDocumentFileAsync(id, cancellationToken);
        if (file.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        model.Refill(Value(file));
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await assistantApi.UpdateDocumentContentAsync(id, model.ToUpdateDocumentContentRequestDto(), cancellationToken);
        if (result.Outcome == ApiOutcome.Conflict)
        {
            ModelState.AddModelError(string.Empty, result.Message ?? "Filen er ændret, siden den blev åbnet.");
            return View(model);
        }

        if (!result.IsSuccess)
        {
            AddErrors(result, nameof(model.Content));
            return View(model);
        }

        TempData[MessageKey] = "Filen er gemt. Det, der stod i filen før, er gemt som en version.";
        return RedirectToAction(nameof(File), new { id });
    }

    /// <summary>Selve filen med filens navn. Streames fra api uden at blive læst ind i hukommelsen.</summary>
    [HttpGet]
    public async Task<IActionResult> Download(Guid id, CancellationToken cancellationToken)
    {
        var download = await assistantApi.OpenDocumentDownloadAsync(id, cancellationToken);
        if (download.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        var value = Value(download);
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(value.Content, value.ContentType, value.FileName);
    }

    /// <summary>Et Markdown-dokument som Word (step 25). Streames fra api.</summary>
    [HttpGet]
    public async Task<IActionResult> ExportDocx(Guid id, CancellationToken cancellationToken)
    {
        var download = await assistantApi.OpenDocumentDocxAsync(id, cancellationToken);
        switch (download.Outcome)
        {
            case ApiOutcome.NotFound:
                return NotFound();
            case ApiOutcome.BadRequest:
                return BadRequest();
        }

        var value = Value(download);
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(value.Content, value.ContentType, value.FileName);
    }

    /// <summary>
    /// Et Markdown-dokument som Word, Excel eller PDF (step 55, format docx, xlsx eller pdf). Streames fra api. Linket bruges af knapperne på filsiden
    /// og af assistenten (værktøjet Eksportér dokument), så et ukendt format giver 400 her uden at kalde api.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Export(Guid id, string? format, CancellationToken cancellationToken)
    {
        if (format is not ("docx" or "xlsx" or "pdf"))
        {
            return BadRequest();
        }

        var download = await assistantApi.OpenDocumentExportAsync(id, format, cancellationToken);
        switch (download.Outcome)
        {
            case ApiOutcome.NotFound:
                return NotFound();
            case ApiOutcome.BadRequest:
                return BadRequest();
        }

        var value = Value(download);
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(value.Content, value.ContentType, value.FileName);
    }

    /// <summary>Omdøb eller flyt en fil (kind=file) eller en mappe (kind=folder).</summary>
    [HttpGet]
    public async Task<IActionResult> Move(Guid id, string? kind, CancellationToken cancellationToken)
    {
        var tree = Value(await assistantApi.GetDocumentTreeAsync(cancellationToken));
        if (kind == "folder")
        {
            var folder = await assistantApi.GetDocumentFolderAsync(id, cancellationToken);
            return folder.Outcome == ApiOutcome.NotFound || Value(folder).Folder.IsRoot ? NotFound() : View(Value(folder).ToMoveDocumentsViewModel(tree));
        }

        var file = await assistantApi.GetDocumentFileAsync(id, cancellationToken);
        return file.Outcome == ApiOutcome.NotFound ? NotFound() : View(Value(file).ToMoveDocumentsViewModel(tree));
    }

    [HttpPost]
    public async Task<IActionResult> Move(Guid id, MoveDocumentsViewModel model, CancellationToken cancellationToken)
    {
        var tree = Value(await assistantApi.GetDocumentTreeAsync(cancellationToken));
        model.Folders = DocumentsViewModelMapper.FolderOptions(tree, model.Kind == "folder" ? id : null);
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (model.Kind == "folder")
        {
            var folder = await assistantApi.UpdateDocumentFolderAsync(id, model.ToUpdateDocumentFolderRequestDto(), cancellationToken);
            if (folder.IsSuccess)
            {
                TempData[MessageKey] = $"Mappen hedder nu {folder.Value!.Path}.";
                return RedirectToAction(nameof(Index), new { id });
            }

            return MoveFailed(folder, model);
        }

        var file = await assistantApi.UpdateDocumentFileAsync(id, model.ToUpdateDocumentFileRequestDto(), cancellationToken);
        if (file.IsSuccess)
        {
            TempData[MessageKey] = $"Filen hedder nu {file.Value!.Path}.";
            return RedirectToAction(nameof(File), new { id });
        }

        return MoveFailed(file, model);
    }

    [HttpPost]
    public async Task<IActionResult> DeleteFile(Guid id, Guid folderId, CancellationToken cancellationToken)
    {
        var result = await assistantApi.DeleteDocumentFileAsync(id, cancellationToken);
        if (result.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        Value(result);
        TempData[MessageKey] = "Filen er lagt i papirkurven.";
        return RedirectToAction(nameof(Index), new { id = folderId });
    }

    [HttpPost]
    public async Task<IActionResult> DeleteFolder(Guid id, Guid? parentId, CancellationToken cancellationToken)
    {
        var result = await assistantApi.DeleteDocumentFolderAsync(id, cancellationToken);
        if (result.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        Report(result, "Mappen er lagt i papirkurven med alt i den.");
        return RedirectToAction(nameof(Index), new { id = result.IsSuccess ? parentId : id });
    }

    [HttpGet]
    public async Task<IActionResult> Trash(CancellationToken cancellationToken) =>
        View(Value(await assistantApi.GetDocumentTrashAsync(cancellationToken)).ToTrashDocumentsViewModel(TempData[MessageKey] as string, TempData[ErrorKey] as string));

    [HttpPost]
    public async Task<IActionResult> RestoreFile(Guid id, CancellationToken cancellationToken)
    {
        var result = await assistantApi.RestoreDocumentFileAsync(id, cancellationToken);
        Report(result, result.IsSuccess ? $"Filen er gendannet som {result.Value!.Path}." : null);
        return RedirectToAction(nameof(Trash));
    }

    [HttpPost]
    public async Task<IActionResult> RestoreFolder(Guid id, CancellationToken cancellationToken)
    {
        var result = await assistantApi.RestoreDocumentFolderAsync(id, cancellationToken);
        Report(result, result.IsSuccess ? $"Mappen er gendannet som {result.Value!.Path}." : null);
        return RedirectToAction(nameof(Trash));
    }

    [HttpPost]
    public async Task<IActionResult> PurgeFile(Guid id, CancellationToken cancellationToken)
    {
        Report(await assistantApi.PurgeDocumentFileAsync(id, cancellationToken), "Filen er slettet for altid.");
        return RedirectToAction(nameof(Trash));
    }

    [HttpPost]
    public async Task<IActionResult> PurgeFolder(Guid id, CancellationToken cancellationToken)
    {
        Report(await assistantApi.PurgeDocumentFolderAsync(id, cancellationToken), "Mappen er slettet for altid.");
        return RedirectToAction(nameof(Trash));
    }

    [HttpPost]
    public async Task<IActionResult> EmptyTrash(CancellationToken cancellationToken)
    {
        Report(await assistantApi.EmptyDocumentTrashAsync(cancellationToken), "Papirkurven er tømt.");
        return RedirectToAction(nameof(Trash));
    }

    [HttpGet]
    public async Task<IActionResult> Versions(Guid id, CancellationToken cancellationToken)
    {
        var versions = await assistantApi.GetDocumentVersionsAsync(id, cancellationToken);
        return versions.Outcome == ApiOutcome.NotFound ? NotFound() : View(Value(versions).ToVersionsDocumentsViewModel());
    }

    [HttpGet]
    public async Task<IActionResult> Version(Guid id, CancellationToken cancellationToken)
    {
        var version = await assistantApi.GetDocumentVersionAsync(id, cancellationToken);
        return version.Outcome == ApiOutcome.NotFound ? NotFound() : View(Value(version).ToVersionDocumentsViewModel(TempData[ErrorKey] as string));
    }

    [HttpPost]
    public async Task<IActionResult> RestoreVersion(Guid id, CancellationToken cancellationToken)
    {
        var result = await assistantApi.RestoreDocumentVersionAsync(id, cancellationToken);
        if (result.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        // En original i et andet format end Markdown kan kun ses, ikke gendannes (409, step 54).
        if (result.Outcome == ApiOutcome.Conflict)
        {
            TempData[ErrorKey] = result.Message ?? "Versionen kan ikke gendannes.";
            return RedirectToAction(nameof(Version), new { id });
        }

        TempData[MessageKey] = "Versionen er gendannet. Det, der stod i filen før, er gemt som en ny version.";
        return RedirectToAction(nameof(File), new { id = Value(result).File.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Search(string? q, CancellationToken cancellationToken)
    {
        var query = q?.Trim();
        var result = string.IsNullOrEmpty(query) ? null : Value(await assistantApi.SearchDocumentsAsync(query[..Math.Min(query.Length, 500)], 20, cancellationToken));
        return View(DocumentsViewModelMapper.ToSearchDocumentsViewModel(query, result));
    }

    /// <summary>Vedhæfter en fil fra siden Assistent: den gemmes i Dokumenthotel/Vedhæftninger, og id'et sendes med beskeden.</summary>
    [HttpPost]
    [RequestSizeLimit(DocumentsViewModelMapper.MaxUploadBytes + 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = DocumentsViewModelMapper.MaxUploadBytes + 1024 * 1024)]
    public async Task<IActionResult> Attach(IFormFile? file, CancellationToken cancellationToken)
    {
        var error = CheckUpload(file);
        if (error is not null)
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return Json(DocumentsViewModelMapper.ToAttachResultDocumentsViewModel(error));
        }

        await using var content = file!.OpenReadStream();
        var result = await assistantApi.AttachDocumentAsync(content, file.FileName, file.ContentType, cancellationToken);
        if (!result.IsSuccess)
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return Json(DocumentsViewModelMapper.ToAttachResultDocumentsViewModel(ErrorText(result) ?? "Filen kunne ikke vedhæftes."));
        }

        return Json(result.Value!.ToAttachResultDocumentsViewModel(file.FileName));
    }

    /// <summary>Om der er en fil, og om den er for stor. Typen tjekker api, som også laver filen til Markdown (step 54).</summary>
    private static string? CheckUpload(IFormFile? file)
    {
        if (file is null || file.Length == 0)
        {
            return "Vælg en fil.";
        }

        return file.Length > DocumentsViewModelMapper.MaxUploadBytes ? "Filen må højst være 25 MB." : null;
    }

    private IActionResult MoveFailed(ApiResult result, MoveDocumentsViewModel model)
    {
        if (result.Outcome == ApiOutcome.NotFound)
        {
            return NotFound();
        }

        if (result.Outcome == ApiOutcome.Conflict)
        {
            ModelState.AddModelError(nameof(model.Name), result.Message ?? "Navnet er taget.");
        }
        else
        {
            AddErrors(result, nameof(model.Name));
        }

        return View(model);
    }

    /// <summary>Beskeden efter en handling: message ved succes, ellers fejlen fra api (forkert navn, navnet er taget osv.).</summary>
    private void Report(ApiResult result, string? message)
    {
        if (result.IsSuccess)
        {
            TempData[MessageKey] = message;
            return;
        }

        if (result.Outcome is not (ApiOutcome.BadRequest or ApiOutcome.Conflict or ApiOutcome.NotFound))
        {
            Value(result);
        }

        TempData[ErrorKey] = ErrorText(result) ?? "Det lykkedes ikke.";
    }

    private static string? ErrorText(ApiResult result) =>
        result.Errors.SelectMany(x => x.Value).FirstOrDefault() ?? (result.Outcome is ApiOutcome.Conflict or ApiOutcome.NotFound ? result.Message : null);

    private void AddErrors(ApiResult result, params string[] fields)
    {
        if (result.Outcome != ApiOutcome.BadRequest)
        {
            Value(result);
        }

        ModelState.AddErrors(result.Errors, fields);
    }

    private static T Value<T>(ApiResult<T> result) =>
        result.IsSuccess && result.Value is not null ? result.Value : throw new InvalidOperationException($"Uventet svar fra api: {result.Outcome}. {result.Message}");

    private static void Value(ApiResult result)
    {
        if (!result.IsSuccess)
        {
            throw new InvalidOperationException($"Uventet svar fra api: {result.Outcome}. {result.Message}");
        }
    }
}
