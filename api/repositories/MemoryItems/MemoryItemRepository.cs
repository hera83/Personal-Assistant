using api.Data;
using api.Data.Models;
using api.Extensions;
using api.Infrastructure.AiAdapters.Dtos;
using api.Repositories.DocumentChunks;
using api.Repositories.MemoryItems.Dtos;
using api.Repositories.MemoryItems.Interfaces;
using api.Repositories.MemoryItems.Mappers;
using Microsoft.EntityFrameworkCore;

namespace api.Repositories.MemoryItems;

/// <summary>
/// Hukommelsen (tabellen MemoryItems og søgeindekset MemoryItemSearch). Triggere holder indekset ved lige, når der indsættes og
/// rettes. Ved sletning fjerner repositoriet selv rækkerne fra indekset (AddMemorySearch har ingen triggere ved sletning). De godkendte
/// hukommelsers embeddings ligger i MemoryItemEmbeddings (step 25), slettes med hukommelsen og fjernes, når teksten rettes.
/// </summary>
public class MemoryItemRepository(ApiDbContext dbContext) : IMemoryItemRepository
{
    public Task<List<MemoryItemDto>> GetAllAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.MemoryItems.AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.UpdatedAt).ThenBy(x => x.Id)
            .Select(MemoryItemMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public Task<MemoryItemDto?> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken = default) =>
        dbContext.MemoryItems.AsNoTracking()
            .Where(x => x.UserId == userId && x.Id == id)
            .Select(MemoryItemMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<MemoryItemDto> CreateAsync(Guid userId, CreateMemoryItemDto dto, CancellationToken cancellationToken = default)
    {
        var entity = dto.ToEntity(userId);
        dbContext.MemoryItems.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<MemoryItemDto?> UpdateAsync(Guid userId, Guid id, UpdateMemoryItemDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.MemoryItems.FirstOrDefaultAsync(x => x.UserId == userId && x.Id == id, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        var previousText = entity.Text;
        dto.ApplyTo(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        if (entity.Text != previousText)
        {
            // Embeddingen passer ikke længere til teksten. EmbeddingWorker beregner den igen (step 25).
            await dbContext.MemoryItemEmbeddings.Where(x => x.MemoryItemId == id).ExecuteDeleteAsync(cancellationToken);
        }

        return entity.ToDto();
    }

    public async Task<MemoryItemDto?> ApproveAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.MemoryItems.FirstOrDefaultAsync(x => x.UserId == userId && x.Id == id, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        entity.Status = MemoryStatus.Approved;
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<bool> DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        if (!await dbContext.MemoryItems.AnyAsync(x => x.UserId == userId && x.Id == id, cancellationToken))
        {
            return false;
        }

        var key = Key(id);
        await dbContext.Database.ExecuteSqlAsync($"""DELETE FROM "MemoryItemSearch" WHERE "MemoryItemId" = {key}""", cancellationToken);
        return await dbContext.MemoryItems.Where(x => x.UserId == userId && x.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;
    }

    public async Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var userKey = Key(userId);
        await dbContext.Database.ExecuteSqlAsync($"""DELETE FROM "MemoryItemSearch" WHERE "UserId" = {userKey}""", cancellationToken);
        return await dbContext.MemoryItems.Where(x => x.UserId == userId).ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<List<MemoryItemDto>> SearchAsync(Guid userId, string text, int take, bool approvedOnly = true, AiQueryVectorDto? vector = null,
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
            : await dbContext.Database.SqlQuery<MemorySearchRowDto>($"""
                SELECT "MemoryItemId", bm25("MemoryItemSearch") AS "Score"
                FROM "MemoryItemSearch"
                WHERE "MemoryItemSearch" MATCH {query} AND "UserId" = {userKey}
                ORDER BY "Score"
                LIMIT {candidates}
                """).ToListAsync(cancellationToken);
        var keywordIds = rows.Select(x => Guid.Parse(x.MemoryItemId)).ToList();
        var similar = vector is null ? [] : await SimilarAsync(userId, vector, candidates, approvedOnly, cancellationToken);
        var ids = keywordIds.Union(similar.Select(x => x.Id)).ToList();
        if (ids.Count == 0)
        {
            return [];
        }

        var items = await dbContext.MemoryItems.AsNoTracking()
            .Where(x => x.UserId == userId && ids.Contains(x.Id) && (!approvedOnly || x.Status == MemoryStatus.Approved))
            .Select(MemoryItemMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

        // Lavere er bedre: bm25 uden vektor, ellers den vendte score fra Reciprocal Rank Fusion (step 25).
        var found = items.Select(x => x.Id).ToHashSet();
        var scores = vector is null
            ? rows.ToDictionary(x => Guid.Parse(x.MemoryItemId), x => x.Score)
            : VectorMath.Fuse(keywordIds.Where(found.Contains).ToList(), similar.Select(x => x.Id).Where(found.Contains).ToList())
                .ToDictionary(x => x.Key, x => -x.Value);
        return items.OrderBy(x => scores[x.Id]).ThenByDescending(x => x.UpdatedAt).Take(take).ToList();
    }

    /// <summary>Hukommelserne, hvis embedding ligner vektoren mest (cosinus i hukommelsen).</summary>
    private async Task<List<(Guid Id, float Similarity)>> SimilarAsync(Guid userId, AiQueryVectorDto vector, int take, bool approvedOnly,
        CancellationToken cancellationToken)
    {
        var stored = await dbContext.MemoryItemEmbeddings.AsNoTracking()
            .Where(x => x.UserId == userId && x.Model == vector.Model && (!approvedOnly || x.MemoryItem!.Status == MemoryStatus.Approved))
            .Select(x => new { x.MemoryItemId, x.Vector })
            .ToListAsync(cancellationToken);
        return VectorMath.Rank(stored.Select(x => (x.MemoryItemId, x.Vector)), vector.Values, vector.MinSimilarity, take);
    }

    public async Task<List<(Guid Id, string Text)>> GetPendingEmbeddingsAsync(string model, int maxChars, int take,
        CancellationToken cancellationToken = default)
    {
        var rows = await dbContext.MemoryItems.AsNoTracking()
            .Where(x => x.Status == MemoryStatus.Approved && !dbContext.MemoryItemEmbeddings.Any(e => e.MemoryItemId == x.Id && e.Model == model))
            .OrderByDescending(x => x.Id)
            .Take(take)
            .Select(x => new { x.Id, x.Text })
            .ToListAsync(cancellationToken);
        return rows.Select(x => (x.Id, MemoryItemMapper.EmbeddingText(x.Text, maxChars))).ToList();
    }

    public async Task<int> SaveEmbeddingsAsync(string model, int maxChars, IReadOnlyList<(Guid Id, string Text, float[] Vector)> vectors,
        CancellationToken cancellationToken = default)
    {
        if (vectors.Count == 0)
        {
            return 0;
        }

        // Kun hukommelser, der stadig findes, er godkendt og har samme tekst som den, vektoren er beregnet ud fra.
        var ids = vectors.Select(x => x.Id).ToList();
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var current = await dbContext.MemoryItems.AsNoTracking()
            .Where(x => ids.Contains(x.Id) && x.Status == MemoryStatus.Approved)
            .Select(x => new { x.Id, x.UserId, x.Text })
            .ToDictionaryAsync(x => x.Id, cancellationToken);
        var saved = vectors.Where(x => current.TryGetValue(x.Id, out var row) && MemoryItemMapper.EmbeddingText(row.Text, maxChars) == x.Text).ToList();
        var savedIds = saved.Select(x => x.Id).ToList();
        await dbContext.MemoryItemEmbeddings.Where(x => savedIds.Contains(x.MemoryItemId)).ExecuteDeleteAsync(cancellationToken);
        dbContext.MemoryItemEmbeddings.AddRange(saved.Select(x => new MemoryItemEmbedding
        {
            MemoryItemId = x.Id,
            UserId = current[x.Id].UserId,
            Model = model,
            Vector = VectorMath.ToBytes(x.Vector)
        }));
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return saved.Count;
    }

    public async Task<(int Done, int Total)> CountEmbeddingsAsync(string model, CancellationToken cancellationToken = default)
    {
        var approved = dbContext.MemoryItems.Where(x => x.Status == MemoryStatus.Approved);
        return (await approved.CountAsync(x => dbContext.MemoryItemEmbeddings.Any(e => e.MemoryItemId == x.Id && e.Model == model), cancellationToken),
            await approved.CountAsync(cancellationToken));
    }

    public Task<List<MemoryItemDto>> GetApprovedAsync(Guid userId, int take, CancellationToken cancellationToken = default) =>
        dbContext.MemoryItems.AsNoTracking()
            .Where(x => x.UserId == userId && x.Status == MemoryStatus.Approved)
            .OrderByDescending(x => x.UpdatedAt).ThenBy(x => x.Id)
            .Take(take)
            .Select(MemoryItemMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    // Guid gemmes som tekst med store bogstaver i SQLite.
    private static string Key(Guid id) => id.ToString().ToUpperInvariant();
}
