namespace web.ViewModels.Mail;

public class MailAttachmentViewModel
{
    public Guid Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string SizeText { get; set; } = string.Empty;

    /// <summary>Kan den gemmes i Dokumenter (Markdown, tekst, CSV, PDF og Word på højst 25 MB)?</summary>
    public bool CanSave { get; set; }
}
