namespace api.Repositories.DocumentFiles.Dtos;

/// <summary>
/// Teksten i en fil eller en version. Truncated er sat, når teksten er afkortet til det, kalderen bad om. Extracted er sat for PDF og DOCX,
/// hvor teksten er læst ud af filen uden opsætning, og Unreadable, når filen ikke kunne læses (fx en ødelagt eller krypteret PDF).
/// </summary>
public class DocumentTextDto
{
    public string Text { get; set; } = string.Empty;
    public bool Truncated { get; set; }
    public bool Extracted { get; set; }
    public bool Unreadable { get; set; }
}
