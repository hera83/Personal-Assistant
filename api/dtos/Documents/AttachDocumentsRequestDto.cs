using Microsoft.AspNetCore.Mvc;

namespace api.Dtos.Documents;

/// <summary>Formularen til en vedhæftning: filen (feltet file).</summary>
public class AttachDocumentsRequestDto
{
    [FromForm]
    public IFormFile? File { get; set; }
}
