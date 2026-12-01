using api.Services.Mail.Dtos.Imap;

namespace api.Services.Mail.Interfaces;

/// <summary>
/// En åben IMAP-forbindelse til postkassen (step 20). Én mappe er åben ad gangen og kun til læsning. Alle fejl kastes som MailException.
/// Lukkes med DisposeAsync, som logger ud.
/// </summary>
public interface IMailSession : IAsyncDisposable
{
    /// <summary>Kan serveren IDLE, så nye mails kommer med det samme? Ellers hentes de i hver runde.</summary>
    bool SupportsIdle { get; }

    /// <summary>Åbner en mappe til læsning. 404, når mappen ikke findes.</summary>
    Task<MailFolderInfoDto> OpenFolderAsync(string folder, CancellationToken cancellationToken = default);

    /// <summary>UID'erne på mails, serveren har modtaget siden datoen, i den åbne mappe.</summary>
    Task<IReadOnlyList<long>> SearchSinceAsync(DateTime sinceUtc, CancellationToken cancellationToken = default);

    /// <summary>UID'erne over lastUid i den åbne mappe.</summary>
    Task<IReadOnlyList<long>> SearchAfterAsync(long lastUid, CancellationToken cancellationToken = default);

    /// <summary>Alle UID'er i den åbne mappe, til at finde mails, der er slettet på serveren.</summary>
    Task<IReadOnlyList<long>> GetAllUidsAsync(CancellationToken cancellationToken = default);

    /// <summary>Henter og læser mails i den åbne mappe. Mails over grænsen hentes kun med headerne.</summary>
    Task<IReadOnlyList<FetchedMailDto>> FetchAsync(IReadOnlyList<long> uids, CancellationToken cancellationToken = default);

    /// <summary>
    /// Venter med IDLE på ændringer i den åbne mappe (nye eller slettede mails) i højst timeout. true, hvis der kom en ændring.
    /// Uden IDLE returneres false med det samme.
    /// </summary>
    Task<bool> WaitForChangesAsync(TimeSpan timeout, CancellationToken cancellationToken = default);
}
