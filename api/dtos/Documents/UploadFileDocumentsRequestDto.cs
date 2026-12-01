using Microsoft.AspNetCore.Mvc;

namespace api.Dtos.Documents;

/// <summary>Formularen til upload: mappen og filen (feltet file).</summary>
public class UploadFileDocumentsRequestDto
{
    [FromForm]
    public Guid FolderId { get; set; }

    [FromForm]
    public IFormFile? File { get; set; }
}
