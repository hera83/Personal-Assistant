namespace api.Managers.Mail.Dtos;

/// <summary>En vedhæftning, der er gemt i Dokumenter: filens id og stien, fx "Dokumenthotel/Mail/Tilbud.pdf".</summary>
public class SavedAttachmentDto
{
    public Guid FileId { get; set; }
    public string Path { get; set; } = string.Empty;
}
