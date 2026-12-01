using api.Infrastructure.AiAdapters.Dtos;
using api.Repositories.MailMessages.Dtos;

namespace api.Repositories.MailMessages.Interfaces;

/// <summary>De hentede mails med vedhæftningernes liste og søgeindekset MailMessageSearch. Bruger-ejede (Documents/MailMessages.md).</summary>
public interface IMailMessageRepository
{
    Task<MailMessagePageDto> GetPageAsync(Guid userId, int skip, int take, bool unreadOnly, DateTime? sinceUtc, CancellationToken cancellationToken = default);

    /// <summary>Mails, der passer til teksten, bedste først: FTS5 og, med en vektor, også embeddings slået sammen med Reciprocal Rank Fusion (step 25).</summary>
    Task<List<MailMessageListItemDto>> SearchAsync(Guid userId, string text, int take, AiQueryVectorDto? vector = null,
        CancellationToken cancellationToken = default);

    /// <summary>Mails uden embedding fra modellen på tværs af brugere (EmbeddingWorker), nyeste først, med teksten til embeddingen.</summary>
    Task<List<(Guid Id, string Text)>> GetPendingEmbeddingsAsync(string model, int maxChars, int take, CancellationToken cancellationToken = default);

    /// <summary>Gemmer vektorerne for mails, der stadig findes, og erstatter en ældre vektor. Antallet, der blev gemt.</summary>
    Task<int> SaveEmbeddingsAsync(string model, int maxChars, IReadOnlyList<(Guid Id, string Text, float[] Vector)> vectors,
        CancellationToken cancellationToken = default);

    /// <summary>Antallet af mails med en embedding fra modellen og i alt.</summary>
    Task<(int Done, int Total)> CountEmbeddingsAsync(string model, CancellationToken cancellationToken = default);

    Task<MailMessageDto?> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    Task<bool> SetReadAsync(Guid userId, Guid id, bool isRead, CancellationToken cancellationToken = default);

    Task<MailMessageListItemDto?> AddAsync(CreateMailMessageDto dto, CancellationToken cancellationToken = default);

    Task<List<MailMessageUidDto>> GetUidsAsync(Guid mailboxId, string folder, long uidValidity, CancellationToken cancellationToken = default);

    Task<int> DeleteByIdsAsync(Guid mailboxId, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    Task<int> DeleteFolderAsync(Guid mailboxId, string folder, CancellationToken cancellationToken = default);

    Task<int> DeleteAllForMailboxAsync(Guid mailboxId, CancellationToken cancellationToken = default);

    Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default);
}
