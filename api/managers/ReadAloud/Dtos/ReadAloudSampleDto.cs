namespace api.Managers.ReadAloud.Dtos;

/// <summary>Prøv oplæsningen (step 58): hele teksten som PCM16 mono i SampleRate, når Outcome er Success.</summary>
public class ReadAloudSampleDto
{
    /// <summary>Success, NoSpeechOut (rollen Tale ud kan ikke bruges) eller Empty (intet at læse op).</summary>
    public ReadAloudOutcome Outcome { get; set; }

    public int SampleRate { get; set; }
    public byte[] Pcm16 { get; set; } = [];
}
