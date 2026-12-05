using api.Managers.ReadAloud.Dtos;

namespace api.Managers.ReadAloud.Interfaces;

/// <summary>
/// Oplæsning af dokumenter (step 56): gør et Markdown-dokument klar som sætninger og laver én sætning ad gangen til tale med rollen Tale ud.
/// Selve oplæsningen på forbindelsen (pause, fortsæt, stop og hvor langt den er) styres af ReadAloudSession (ReadAloud/ReadAloud.md).
/// </summary>
public interface IReadAloudManager
{
    /// <summary>
    /// Finder dokumentet ud fra stien og gør det klar. FromHeading starter ved den overskrift, der passer bedst. Step 60: har dokumentet dele,
    /// brugeren ikke har svaret på, om skal springes over, og har brugeren ikke svaret nu (Skip), er udfaldet NeedsAnswer med spørgsmålet.
    /// Ellers er det, der springes over, taget ud af sætningerne, og svaret og dokumentets data er gemt i oplæsningsprofilen.
    /// </summary>
    Task<ReadAloudPreparationDto> PrepareAsync(Guid userId, ReadAloudRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>Prøv oplæsningen (step 58): teksten delt i sætninger, som den læses op, med brugerens egne forkortelser.</summary>
    Task<List<ReadAloudSentenceDto>> PreviewAsync(Guid userId, string text, CancellationToken cancellationToken = default);

    /// <summary>
    /// Prøv oplæsningen (step 58): hele teksten som lyd med brugerens stemme, hastighed og forkortelser og de samme pauser som et dokument.
    /// NoSpeechOut, når rollen Tale ud ikke kan bruges, og Empty, når der intet er at læse op.
    /// </summary>
    Task<ReadAloudSampleDto> SpeakAsync(Guid userId, string text, CancellationToken cancellationToken = default);

    /// <summary>Én sætning som lyd med brugerens stemme og hastighed. null, når rollen Tale ud ikke kan bruges.</summary>
    Task<ReadAloudAudioDto?> SynthesizeAsync(Guid userId, string text, CancellationToken cancellationToken = default);
}
