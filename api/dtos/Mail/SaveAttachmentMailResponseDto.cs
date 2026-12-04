namespace api.Dtos.Mail;

public class SaveAttachmentMailResponseDto
{
    public Guid FileId { get; set; }

    /// <summary>Stien i Dokumenter, fx "Dokumenthotel/Mail/Tilbud.md". Vedhæftningen gemmes altid som Markdown (step 54).</summary>
    public string Path { get; set; } = string.Empty;

    /// <summary>Endelsen på vedhæftningen, når den er lavet om til Markdown, fx ".pdf". null for en .md.</summary>
    public string? ConvertedFrom { get; set; }

    /// <summary>Det, der ikke kom med i Markdown, fx "2 billeder kom ikke med.".</summary>
    public List<string> Warnings { get; set; } = [];
}
