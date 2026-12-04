using api.Managers.ReadAloud.Dtos;

namespace api.Managers.ReadAloud.Interfaces;

/// <summary>
/// Oplæsning af dokumenter (step 56): gør et Markdown-dokument klar som sætninger og laver én sætning ad gangen til tale med rollen Tale ud.
/// Selve oplæsningen på forbindelsen (pause, fortsæt, stop og hvor langt den er) styres af ReadAloudSession (ReadAloud/ReadAloud.md).
/// </summary>
public interface IReadAloudManager
{
    /// <summary>Finder dokumentet ud fra stien og gør det klar. fromHeading starter ved den overskrift, der passer bedst.</summary>
    Task<ReadAloudPreparationDto> PrepareAsync(Guid userId, string path, string? fromHeading, CancellationToken cancellationToken = default);

    /// <summary>Én sætning som lyd med brugerens stemme og hastighed. null, når rollen Tale ud ikke kan bruges.</summary>
    Task<ReadAloudAudioDto?> SynthesizeAsync(Guid userId, string text, CancellationToken cancellationToken = default);
}
