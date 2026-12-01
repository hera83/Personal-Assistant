namespace web.ViewModels.Documents;

/// <summary>En fil i listen med ikon, størrelse, tidspunkt og kilde på dansk. Typen ses af ikonet og endelsen.</summary>
public class FileRowViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public string SizeText { get; set; } = string.Empty;
    public string UpdatedText { get; set; } = string.Empty;
    public string SourceText { get; set; } = string.Empty;
}
