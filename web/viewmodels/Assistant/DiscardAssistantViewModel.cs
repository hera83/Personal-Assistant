namespace web.ViewModels.Assistant;

/// <summary>Svaret på Assistant/Discard (step 45): om samtalen er slettet, ellers en besked til vinduet under Ny samtale. js/assistant.js læser ok og error.</summary>
public class DiscardAssistantViewModel
{
    public bool Ok { get; set; }

    public string? Error { get; set; }
}
