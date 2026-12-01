using System.Text.Json;
using api.Data;
using api.Data.Models;
using api.Extensions;
using api.Infrastructure.AiAdapters.Dtos;
using api.Repositories.DocumentChunks;
using api.Repositories.MailMessages.Dtos;
using api.Repositories.MailMessages.Interfaces;
using api.Repositories.MailMessages.Mappers;
using Microsoft.EntityFrameworkCore;

namespace api.Repositories.MailMessages;

/// <summary>
/// De hentede mails (step 20): tabellen MailMessages med vedhæftningernes liste (MailAttachments, ejes af mailen, repositories.md regel 4)
/// og søgeindekset MailMessageSearch. Triggere holder indekset ved lige, når der indsættes og rettes. Ved sletning fjerner repositoriet
/// selv rækkerne fra indekset (AddMailSearch har ingen trigger ved sletning), før mailene slettes. Mailenes embeddings ligger i
/// MailMessageEmbeddings (step 25) og slettes med mailen.
/// </summary>
public class MailMessageRepository(ApiDbContext dbContext) : IMailMessageRepository
{
    /// <summary>Så mange id'er sendes som parametre i én sætning, når søgeindekset ryddes.</summary>
    private const int DeleteBatchSize = 500;

    public async Task<MailMessagePageDto> GetPageAsync(Guid userId, int skip, int take, bool unreadOnly, DateTime? sinceUtc,
        CancellationToken cancellationToken = default)
    {
        var mine = dbContext.MailMessages.AsNoTracking().Where(x => x.UserId == userId);
        var query = mine;
        if (unreadOnly)
        {
            query = query.Where(x => !x.IsRead);
        }

        if (sinceUtc is not null)
        {
            query = query.Where(x => x.SentAt >= sinceUtc.Value);
        }

        return new MailMessagePageDto
        {
            Items = await query.OrderByDescending(x => x.SentAt).ThenByDescending(x => x.Id)
                .Skip(Math.Max(0, skip)).Take(Math.Clamp(take, 1, 200))
                .Select(MailMessageMapper.ToListItemExpression)
                .ToListAsync(cancellationToken),
            TotalCount = await query.CountAsync(cancellationToken),
            UnreadCount = await mine.CountAsync(x => !x.IsRead, cancellationToken)
        };
    }

    public async Task<List<MailMessageListItemDto>> SearchAsync(Guid userId, string text, int take, AiQueryVectorDto? vector = null,
        CancellationToken cancellationToken = default)
    {
        if (take <= 0)
        {
            return [];
        }

        var query = DocumentSearchQuery.Build(text);
        var userKey = Key(userId);
        var candidates = take * 4;
        var rows = query is null
            ? []
            : await dbContext.Database.SqlQuery<MailSearchRowDto>($"""
                SELECT "MailMessageId", bm25("MailMessageSearch", 0.0, 0.0, 3.0, 2.0, 1.0) AS "Score"
                FROM "MailMessageSearch"
                WHERE "MailMessageSearch" MATCH {query} AND "UserId" = {userKey}
                ORDER BY "Score"
                LIMIT {candidates}
                """).ToListAsync(cancellationToken);
        var keywordIds = rows.Select(x => Guid.Parse(x.MailMessageId)).ToList();
        var similar = vector is null ? [] : await SimilarAsync(userId, vector, candidates, cancellationToken);
        var ids = keywordIds.Union(similar.Select(x => x.Id)).ToList();
        if (ids.Count == 0)
        {
            return [];
        }

        var items = await dbContext.MailMessages.AsNoTracking()
            .Where(x => x.UserId == userId && ids.Contains(x.Id))
            .Select(MailMessageMapper.ToListItemExpression)
            .ToListAsync(cancellationToken);

        // Lavere er bedre: bm25 uden vektor, ellers den vendte score fra Reciprocal Rank Fusion (step 25).
        var found = items.Select(x => x.Id).ToHashSet();
        var scores = vector is null
            ? rows.ToDictionary(x => Guid.Parse(x.MailMessageId), x => x.Score)
            : VectorMath.Fuse(keywordIds.Where(found.Contains).ToList(), similar.Select(x => x.Id).Where(found.Contains).ToList())
                .ToDictionary(x => x.Key, x => -x.Value);
        return items.OrderBy(x => scores[x.Id]).ThenByDescending(x => x.SentAt).Take(take).ToList();
    }

    /// <summary>Mailene, hvis embedding ligner vektoren mest (cosinus i hukommelsen).</summary>
    private async Task<List<(Guid Id, float Similarity)>> SimilarAsync(Guid userId, AiQueryVectorDto vector, int take, CancellationToken cancellationToken)
    {
        var stored = await dbContext.MailMessageEmbeddings.AsNoTracking()
            .Where(x => x.UserId == userId && x.Model == vector.Model)
            .Select(x => new { x.MailMessageId, x.Vector })
            .ToListAsync(cancellationToken);
        return VectorMath.Rank(stored.Select(x => (x.MailMessageId, x.Vector)), vector.Values, vector.MinSimilarity, take);
    }

    public async Task<List<(Guid Id, string Text)>> GetPendingEmbeddingsAsync(string model, int maxChars, int take,
        CancellationToken cancellationToken = default)
    {
        var rows = await dbContext.MailMessages.AsNoTracking()
            .Where(x => !dbContext.MailMessageEmbeddings.Any(e => e.MailMessageId == x.Id && e.Model == model))
            .OrderByDescending(x => x.SentAt).ThenByDescending(x => x.Id)
            .Take(take)
            .Select(x => new { x.Id, x.Subject, x.FromName, x.FromAddress, Body = x.TextBody.Substring(0, maxChars) })
            .ToListAsync(cancellationToken);
        return rows.Select(x => (x.Id, MailMessageMapper.EmbeddingText(x.Subject, x.FromName, x.FromAddress, x.Body, maxChars))).ToList();
    }

    public async Task<int> SaveEmbeddingsAsync(string model, int maxChars, IReadOnlyList<(Guid Id, string Text, float[] Vector)> vectors,
        CancellationToken cancellationToken = default)
    {
        if (vectors.Count == 0)
        {
            return 0;
        }

        // I én transaktion, så en mail, der slettes imens, ikke giver en fejl. Teksten tjekkes som for de andre typer, selvom en mail ikke ændres.
        var ids = vectors.Select(x => x.Id).ToList();
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var current = await dbContext.MailMessages.AsNoTracking()
            .Where(x => ids.Contains(x.Id))
            .Select(x => new { x.Id, x.UserId, x.Subject, x.FromName, x.FromAddress, Body = x.TextBody.Substring(0, maxChars) })
            .ToDictionaryAsync(x => x.Id, cancellationToken);
        var saved = vectors
            .Where(x => current.TryGetValue(x.Id, out var row) &&
                        MailMessageMapper.EmbeddingText(row.Subject, row.FromName, row.FromAddress, row.Body, maxChars) == x.Text)
            .ToList();
        var savedIds = saved.Select(x => x.Id).ToList();
        await dbContext.MailMessageEmbeddings.Where(x => savedIds.Contains(x.MailMessageId)).ExecuteDeleteAsync(cancellationToken);
        dbContext.MailMessageEmbeddings.AddRange(saved.Select(x => new MailMessageEmbedding
        {
            MailMessageId = x.Id,
            UserId = current[x.Id].UserId,
            Model = model,
            Vector = VectorMath.ToBytes(x.Vector)
        }));
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return saved.Count;
    }

    public async Task<(int Done, int Total)> CountEmbeddingsAsync(string model, CancellationToken cancellationToken = default) =>
        (await dbContext.MailMessages.CountAsync(x => dbContext.MailMessageEmbeddings.Any(e => e.MailMessageId == x.Id && e.Model == model), cancellationToken),
            await dbContext.MailMessages.CountAsync(cancellationToken));

    public Task<MailMessageDto?> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken = default) =>
        dbContext.MailMessages.AsNoTracking()
            .Where(x => x.UserId == userId && x.Id == id)
            .Select(MailMessageMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<bool> SetReadAsync(Guid userId, Guid id, bool isRead, CancellationToken cancellationToken = default) =>
        await dbContext.MailMessages.Where(x => x.UserId == userId && x.Id == id)
            .ExecuteUpdateAsync(x => x.SetProperty(m => m.IsRead, isRead).SetProperty(m => m.UpdatedAt, DateTime.UtcNow), cancellationToken) > 0;

    /// <summary>Gemmer en hentet mail. null, hvis mailen allerede er gemt (samme mappe, UIDVALIDITY og UID).</summary>
    public async Task<MailMessageListItemDto?> AddAsync(CreateMailMessageDto dto, CancellationToken cancellationToken = default)
    {
        if (await dbContext.MailMessages.AnyAsync(x => x.MailboxId == dto.MailboxId && x.Folder == dto.Folder && x.UidValidity == dto.UidValidity &&
                                                      x.Uid == dto.Uid, cancellationToken))
        {
            return null;
        }

        var entity = dto.ToEntity();
        dbContext.MailMessages.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToListItemDto();
    }

    public Task<List<MailMessageUidDto>> GetUidsAsync(Guid mailboxId, string folder, long uidValidity, CancellationToken cancellationToken = default) =>
        dbContext.MailMessages.AsNoTracking()
            .Where(x => x.MailboxId == mailboxId && x.Folder == folder && x.UidValidity == uidValidity)
            .Select(x => new MailMessageUidDto { Id = x.Id, Uid = x.Uid })
            .ToListAsync(cancellationToken);

    public async Task<int> DeleteByIdsAsync(Guid mailboxId, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
    {
        var deleted = 0;
        foreach (var batch in ids.Chunk(DeleteBatchSize))
        {
            await DeleteFromSearchAsync(batch, cancellationToken);
            deleted += await dbContext.MailMessages.Where(x => x.MailboxId == mailboxId && batch.Contains(x.Id)).ExecuteDeleteAsync(cancellationToken);
        }

        return deleted;
    }

    public async Task<bool> DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        if (!await dbContext.MailMessages.AnyAsync(x => x.UserId == userId && x.Id == id, cancellationToken))
        {
            return false;
        }

        await DeleteFromSearchAsync([id], cancellationToken);
        return await dbContext.MailMessages.Where(x => x.UserId == userId && x.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;
    }

    public async Task<int> DeleteFolderAsync(Guid mailboxId, string folder, CancellationToken cancellationToken = default)
    {
        var mailboxKey = Key(mailboxId);
        await dbContext.Database.ExecuteSqlAsync($"""
            DELETE FROM "MailMessageSearch" WHERE "MailMessageId" IN (SELECT "Id" FROM "MailMessages" WHERE "MailboxId" = {mailboxKey} AND "Folder" = {folder})
            """, cancellationToken);
        return await dbContext.MailMessages.Where(x => x.MailboxId == mailboxId && x.Folder == folder).ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<int> DeleteAllForMailboxAsync(Guid mailboxId, CancellationToken cancellationToken = default)
    {
        var mailboxKey = Key(mailboxId);
        await dbContext.Database.ExecuteSqlAsync($"""
            DELETE FROM "MailMessageSearch" WHERE "MailMessageId" IN (SELECT "Id" FROM "MailMessages" WHERE "MailboxId" = {mailboxKey})
            """, cancellationToken);
        return await dbContext.MailMessages.Where(x => x.MailboxId == mailboxId).ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var userKey = Key(userId);
        await dbContext.Database.ExecuteSqlAsync($"""DELETE FROM "MailMessageSearch" WHERE "UserId" = {userKey}""", cancellationToken);
        return await dbContext.MailMessages.Where(x => x.UserId == userId).ExecuteDeleteAsync(cancellationToken);
    }

    private async Task DeleteFromSearchAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken)
    {
        if (ids.Count == 0)
        {
            return;
        }

        // Id'erne som én JSON-parameter, som SQLite læser med json_each, så sætningen altid er parametriseret.
        var keys = JsonSerializer.Serialize(ids.Select(Key));
        await dbContext.Database.ExecuteSqlAsync(
            $"""DELETE FROM "MailMessageSearch" WHERE "MailMessageId" IN (SELECT "value" FROM json_each({keys}))""", cancellationToken);
    }

    // Guid gemmes som tekst med store bogstaver i SQLite.
    private static string Key(Guid id) => id.ToString().ToUpperInvariant();
}
