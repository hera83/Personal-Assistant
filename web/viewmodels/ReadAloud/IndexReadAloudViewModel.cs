namespace web.ViewModels.ReadAloud;

/// <summary>Siden Oplæsning under Indstillinger (step 58): Prøv oplæsningen, Mine forkortelser og Indbyggede forkortelser.</summary>
public class IndexReadAloudViewModel
{
    public PreviewReadAloudViewModel Preview { get; set; } = new();

    public List<SpeechAbbreviationItemViewModel> Own { get; set; } = [];

    public List<BuiltInAbbreviationViewModel> BuiltIn { get; set; } = [];

    public string? Message { get; set; }
    public string? Error { get; set; }
}
