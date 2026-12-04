namespace api.Tools.DocumentExporting.Dtos;

/// <summary>
/// Resultatet af Eksportér dokument (step 55): dokumentets sti, formatet, navnet på filen, brugeren får, og linket, filen hentes fra. Linket er
/// relativt (/Documents/Export/&lt;id&gt;?format=pdf), fordi kun web kender sin adresse, og filen laves først, når linket åbnes. Den gemmes ikke i
/// dokumenterne.
/// </summary>
public class DocumentExportLinkDto
{
    /// <summary>Markdown-dokumentets fulde sti, fx "Dokumenthotel/Rapporter/Rapport.md".</summary>
    public string Path { get; set; } = string.Empty;

    /// <summary>docx, xlsx eller pdf.</summary>
    public string Format { get; set; } = string.Empty;

    /// <summary>Navnet på den fil, brugeren får, fx "Rapport.pdf".</summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>Adressen i web, filen hentes fra.</summary>
    public string Link { get; set; } = string.Empty;

    /// <summary>Linket som Markdown, klar til svaret: [Rapport.pdf](/Documents/Export/&lt;id&gt;?format=pdf).</summary>
    public string MarkdownLink { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;
}
