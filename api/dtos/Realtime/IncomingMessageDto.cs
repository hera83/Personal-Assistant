namespace api.Dtos.Realtime;

/// <summary>En tekstbesked fra klienten. Feltet type afgør, hvilke af de øvrige felter der bruges.</summary>
public class IncomingMessageDto
{
    public string? Type { get; set; }

    /// <summary>ping: klientens id, som sendes med tilbage i pong.</summary>
    public string? Id { get; set; }

    /// <summary>echo: teksten, der sendes tilbage. user_message: brugerens besked.</summary>
    public string? Text { get; set; }

    /// <summary>user_message og speech_end: samtalen, beskeden hører til. Uden id startes en ny samtale.</summary>
    public Guid? ConversationId { get; set; }

    /// <summary>user_message: svaret læses også op (højttaleren er slået til). Et svar på speech_end læses altid op.</summary>
    public bool? Speak { get; set; }

    /// <summary>user_message: filer, der er vedhæftet beskeden (uploadet med Documents/Attach først).</summary>
    public List<Guid>? AttachmentIds { get; set; }

    /// <summary>user_message, speech_start og speech_end uden conversationId: projektet, den nye samtale startes i (step 18).</summary>
    public Guid? ProjectId { get; set; }

    /// <summary>
    /// speech_start: true, når assistentens stemme var hørbar i browseren, da ytringen begyndte (eller lige før). Så sammenlignes
    /// teksten med det, assistenten har sagt, og ekko bliver ingen besked (step 27). Uden feltet sammenlignes intet.
    /// </summary>
    public bool? Playback { get; set; }

    /// <summary>confirmation_response: kaldet, svaret gælder.</summary>
    public string? CallId { get; set; }

    /// <summary>confirmation_response: true for Godkend, false for Afvis.</summary>
    public bool? Approved { get; set; }

    /// <summary>Mødet til meeting_start (step 15).</summary>
    public Guid? MeetingId { get; set; }

    /// <summary>read_aloud_control og read_aloud_played: oplæsningen, beskeden gælder (step 56).</summary>
    public Guid? ReadId { get; set; }

    /// <summary>read_aloud_control: pause, resume, stop eller skip (step 61).</summary>
    public string? Action { get; set; }

    /// <summary>read_aloud_played: sætningen (0-baseret), browseren har spillet færdig.</summary>
    public int? Index { get; set; }
}
