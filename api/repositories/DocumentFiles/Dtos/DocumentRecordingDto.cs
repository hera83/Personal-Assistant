namespace api.Repositories.DocumentFiles.Dtos;

/// <summary>En mødeoptagelse, der skrives løbende: stien relativt til app_files/ og den absolutte sti, optagelsen skriver til.</summary>
public class DocumentRecordingDto
{
    public string RelativePath { get; set; } = string.Empty;
    public string AbsolutePath { get; set; } = string.Empty;
}
