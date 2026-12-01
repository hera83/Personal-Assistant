namespace api.Managers.Conversations.Dtos;

/// <summary>Tale i et svar (step 12).</summary>
public class VoiceOptionsDto
{
    /// <summary>Svaret læses op med rollen Tale ud sætning for sætning (AudioStart, Audio og AudioEnd).</summary>
    public bool Speak { get; set; }

    /// <summary>Brugerens besked er sagt (tale ind) og gemmes med kilden voice. Lyden gemmes aldrig.</summary>
    public bool Spoken { get; set; }
}
