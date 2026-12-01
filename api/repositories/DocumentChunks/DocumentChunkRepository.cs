using api.Data;
using api.Data.Models;
using api.Extensions;
using api.Infrastructure.AiAdapters.Dtos;
using api.Repositories.DocumentChunks.Dtos;
using api.Repositories.DocumentChunks.Interfaces;
using api.Repositories.DocumentChunks.Mappers;
using Microsoft.EntityFrameworkCore;

namespace api.Repositories.DocumentChunks;

/// <summary>
/// Afsnittene af brugernes filer. Søgning går gennem FTS5-tabellen DocumentChunkSearch, som triggere holder ved lige, når
/// afsnit tilføjes og slettes (migrationen AddDocumentChunkSearch), og med en vektor også afsnittenes embeddings i DocumentChunkEmbeddings
/// (step 25), som slettes med afsnittet. Afsnit i filer i papirkurven findes aldrig.
/// </summary>
public class DocumentChunkRepository(ApiDbContext dbContext) : IDocumentChunkRepository
{
    public async Task ReplaceForFileAsync(Guid userId, Guid fileId, IReadOnlyList<NewDocumentChunkDto> chunks, CancellationToken cancellationToken = default)
    {
        // Sletning og indsættelse i én transaktion, så to opdelinger af samme fil på samme tid aldrig giver dobbelte afsnit.
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await dbContext.DocumentChunks.Where(x => x.UserId == userId && x.DocumentFileId == fileId).ExecuteDeleteAsync(cancellationToken);
        if (chunks.Count > 0)
        {
            dbContext.DocumentChunks.AddRange(chunks.Select(x => x.ToEntity(userId, fileId)));
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    public Task<List<DocumentChunkHitDto>> SearchAsync(Guid userId, string text, int take, AiQueryVectorDto? vector = null,
        CancellationToken cancellationToken = default) =>
        SearchCoreAsync(userId, text, take, take * 4, null, vector, cancellationToken);

    // Afsnittene i mapperne findes blandt flere kandidater, fordi FTS5-tabellen ikke kender mapperne. Et projekts filer er få nok til det.
    public Task<List<DocumentChunkHitDto>> SearchInFoldersAsync(Guid userId, string text, IReadOnlyCollection<Guid> folderIds, int take,
        AiQueryVectorDto? vector = null, CancellationToken cancellationToken = default) =>
        folderIds.Count == 0
            ? Task.FromResult(new List<DocumentChunkHitDto>())
            : SearchCoreAsync(userId, text, take, Math.Max(take * 4, 400), folderIds, vector, cancellationToken);

    /// <summary>
    /// FTS5 med bm25 og, med en vektor, også cosinus mod afsnittenes embeddings (step 25), slået sammen med Reciprocal Rank Fusion. Uden vektor er
    /// rækkefølgen bm25 som før. Afsnit i filer i papirkurven og uden for mapperne tæller ikke, heller ikke i rangordningerne.
    /// </summary>
    private async Task<List<DocumentChunkHitDto>> SearchCoreAsync(Guid userId, string text, int take, int candidates, IReadOnlyCollection<Guid>? folderIds,
        AiQueryVectorDto? vector, CancellationToken cancellationToken)
    {
        if (take <= 0)
        {
            return [];
        }

        // Guid gemmes som tekst med store bogstaver i SQLite. bm25 vægter filnavnet og overskriften dobbelt
        // (kolonnerne ChunkId, FileId, UserId, FileName, Heading, Content).
        var query = DocumentSearchQuery.Build(text);
        var userKey = userId.ToString().ToUpperInvariant();
        var rows = query is null
            ? []
            : await dbContext.Database.SqlQuery<ChunkSearchRowDto>($"""
                SELECT "ChunkId", bm25("DocumentChunkSearch", 0.0, 0.0, 0.0, 2.0, 2.0, 1.0) AS "Score"
                FROM "DocumentChunkSearch"
                WHERE "DocumentChunkSearch" MATCH {query} AND "UserId" = {userKey}
                ORDER BY "Score"
                LIMIT {candidates}
                """).ToListAsync(cancellationToken);
        var keywordIds = rows.Select(x => Guid.Parse(x.ChunkId)).ToList();
        var similar = vector is null ? [] : await SimilarAsync(userId, vector, candidates, folderIds, cancellationToken);
        var ids = keywordIds.Union(similar.Select(x => x.Id)).ToList();
        if (ids.Count == 0)
        {
            return [];
        }

        var hits = await dbContext.DocumentChunks.AsNoTracking()
            .Where(x => x.UserId == userId && ids.Contains(x.Id) && x.DocumentFile!.DeletedAt == null &&
                        (folderIds == null || folderIds.Contains(x.DocumentFile.FolderId)))
            .Select(DocumentChunkMapper.ToHitDtoExpression)
            .ToListAsync(cancellationToken);
        if (vector is null)
        {
            var scores = rows.ToDictionary(x => Guid.Parse(x.ChunkId), x => x.Score);
            foreach (var hit in hits)
            {
                hit.Score = scores[hit.ChunkId];
            }
        }
        else
        {
            // Højere er bedre i fusionen, så scoren vendes, og den laveste stadig er den bedste.
            var found = hits.Select(x => x.ChunkId).ToHashSet();
            var fused = VectorMath.Fuse(keywordIds.Where(found.Contains).ToList(), similar.Select(x => x.Id).Where(found.Contains).ToList());
            foreach (var hit in hits)
            {
                hit.Score = -fused[hit.ChunkId];
            }
        }

        return hits.OrderBy(x => x.Score).ThenBy(x => x.Ordinal).Take(take).ToList();
    }

    /// <summary>Afsnittene, hvis embedding ligner vektoren mest (cosinus i hukommelsen), kun i filer uden for papirkurven og i mapperne.</summary>
    private async Task<List<(Guid Id, float Similarity)>> SimilarAsync(Guid userId, AiQueryVectorDto vector, int take, IReadOnlyCollection<Guid>? folderIds,
        CancellationToken cancellationToken)
    {
        var stored = await dbContext.DocumentChunkEmbeddings.AsNoTracking()
            .Where(x => x.UserId == userId && x.Model == vector.Model && x.DocumentChunk!.DocumentFile!.DeletedAt == null &&
                        (folderIds == null || folderIds.Contains(x.DocumentChunk.DocumentFile.FolderId)))
            .Select(x => new { x.DocumentChunkId, x.Vector })
            .ToListAsync(cancellationToken);
        return VectorMath.Rank(stored.Select(x => (x.DocumentChunkId, x.Vector)), vector.Values, vector.MinSimilarity, take);
    }

    public async Task<List<(Guid Id, string Text)>> GetPendingEmbeddingsAsync(string model, int maxChars, int take,
        CancellationToken cancellationToken = default)
    {
        var rows = await dbContext.DocumentChunks.AsNoTracking()
            .Where(x => x.DocumentFile!.DeletedAt == null && !dbContext.DocumentChunkEmbeddings.Any(e => e.DocumentChunkId == x.Id && e.Model == model))
            .OrderByDescending(x => x.Id)
            .Take(take)
            .Select(x => new { x.Id, x.Heading, x.Content })
            .ToListAsync(cancellationToken);
        return rows.Select(x => (x.Id, DocumentChunkMapper.EmbeddingText(x.Heading, x.Content, maxChars))).ToList();
    }

    public async Task<int> SaveEmbeddingsAsync(string model, int maxChars, IReadOnlyList<(Guid Id, string Text, float[] Vector)> vectors,
        CancellationToken cancellationToken = default)
    {
        if (vectors.Count == 0)
        {
            return 0;
        }

        // I én transaktion, så et afsnit, der slettes imens, ikke giver en fejl. Kun afsnit med samme tekst som den, vektoren er beregnet ud fra.
        var ids = vectors.Select(x => x.Id).ToList();
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var current = await dbContext.DocumentChunks.AsNoTracking()
            .Where(x => ids.Contains(x.Id))
            .Select(x => new { x.Id, x.UserId, x.Heading, x.Content })
            .ToDictionaryAsync(x => x.Id, cancellationToken);
        var saved = vectors
            .Where(x => current.TryGetValue(x.Id, out var row) && DocumentChunkMapper.EmbeddingText(row.Heading, row.Content, maxChars) == x.Text)
            .ToList();
        var savedIds = saved.Select(x => x.Id).ToList();
        await dbContext.DocumentChunkEmbeddings.Where(x => savedIds.Contains(x.DocumentChunkId)).ExecuteDeleteAsync(cancellationToken);
        dbContext.DocumentChunkEmbeddings.AddRange(saved.Select(x => new DocumentChunkEmbedding
        {
            DocumentChunkId = x.Id,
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
        var chunks = dbContext.DocumentChunks.Where(x => x.DocumentFile!.DeletedAt == null);
        return (await chunks.CountAsync(x => dbContext.DocumentChunkEmbeddings.Any(e => e.DocumentChunkId == x.Id && e.Model == model), cancellationToken),
            await chunks.CountAsync(cancellationToken));
    }

    public Task<DocumentChunkDto?> GetAsync(Guid userId, Guid fileId, int ordinal, CancellationToken cancellationToken = default) =>
        dbContext.DocumentChunks.AsNoTracking()
            .Where(x => x.UserId == userId && x.DocumentFileId == fileId && x.Ordinal == ordinal && x.DocumentFile!.DeletedAt == null)
            .Select(DocumentChunkMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<int> CountForFileAsync(Guid userId, Guid fileId, CancellationToken cancellationToken = default) =>
        dbContext.DocumentChunks.CountAsync(x => x.UserId == userId && x.DocumentFileId == fileId, cancellationToken);

    public Task<int> DeleteForFileAsync(Guid userId, Guid fileId, CancellationToken cancellationToken = default) =>
        dbContext.DocumentChunks.Where(x => x.UserId == userId && x.DocumentFileId == fileId).ExecuteDeleteAsync(cancellationToken);

    public Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.DocumentChunks.Where(x => x.UserId == userId).ExecuteDeleteAsync(cancellationToken);
}
