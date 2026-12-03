namespace web.ViewModels.Assistant;

public class IndexAssistantViewModel
{
    public string AssistantName { get; set; } = string.Empty;

    /// <summary>Assistentens billede fra Indstillinger, eller null for standardikonet.</summary>
    public string? AvatarUrl { get; set; }

    /// <summary>ready, no_model, server_inactive, server_error eller offline. js/assistant.js bruger de samme værdier.</summary>
    public string State { get; set; } = string.Empty;

    /// <summary>Teksten i statusmærket øverst på siden, fx "Klar til samtale".</summary>
    public string StateText { get; set; } = string.Empty;

    public string? ModelName { get; set; }
    public bool IsAdmin { get; set; }

    /// <summary>Samtalen, siden viser, eller null for en ny samtale.</summary>
    public Guid? ConversationId { get; set; }

    public List<AssistantMessageViewModel> Messages { get; set; } = [];

    /// <summary>Navnet på cookien med samtalen, som js/assistant.js sætter og sletter.</summary>
    public string ConversationCookie { get; set; } = string.Empty;

    public int MaxMessageLength { get; set; }

    /// <summary>De filtyper, der kan vedhæftes (accept på filfeltet).</summary>
    public string AttachAccept { get; set; } = string.Empty;

    /// <summary>Projektet, samtalen hører til, eller som en ny samtale startes i (step 18), ellers null.</summary>
    public Guid? ProjectId { get; set; }

    public string? ProjectName { get; set; }

    /// <summary>
    /// Gem samtalehistorik er slået til (step 45): Ny samtale spørger, om samtalen skal gemmes eller slettes. Er den slået fra, er samtalen
    /// midlertidig og slettes af sig selv, så Ny samtale starter bare forfra.
    /// </summary>
    public bool SaveHistory { get; set; } = true;

    /// <summary>Samtalen er ny og startes i projektet: js/assistant.js sender projektets id med den første besked.</summary>
    public bool StartsInProject { get; set; }
}
