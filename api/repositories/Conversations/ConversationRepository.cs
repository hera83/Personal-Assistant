using api.Data;
using api.Data.Models;
using api.Extensions;
using api.Infrastructure.AiAdapters.Dtos;
using api.Repositories.Conversations.Dtos;
using api.Repositories.Conversations.Interfaces;
using api.Repositories.Conversations.Mappers;
using api.Repositories.DocumentChunks;
using Microsoft.EntityFrameworkCore;

namespace api.Repositories.Conversations;

/// <summary>
/// Samtaler og beskeder. Beskederne bruges kun gennem samtalen og ejes derfor her (repositories.md regel 4). Embeddingen af titlen og resuméet
/// ligger i ConversationEmbeddings (step 25), slettes med samtalen og fjernes, når samtalen får et nyt resumé.
/// </summary>
public class ConversationRepository(ApiDbContext dbContext) : IConversationRepository
{
    public const int MaxPageSize = 100;
    public const int MaxSummaryLength = 2000;

    public Task<ConversationDto?> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Conversations.AsNoTracking()
            .Where(x => x.UserId == userId && x.Id == id)
            .Select(ConversationMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<ConversationDto> CreateAsync(Guid userId, CreateConversationDto dto, CancellationToken cancellationToken = default)
    {
        var entity = new Conversation
        {
            UserId = userId,
            Title = dto.Title.Length > 200 ? dto.Title[..200] : dto.Title,
            AssistantName = dto.AssistantName,
            Soul = dto.Soul,
            IsTemporary = dto.IsTemporary,
            ProjectLink = dto.ProjectId is { } projectId ? new ConversationProject { ProjectId = projectId } : null
        };
        dbContext.Conversations.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public Task<List<ConversationMessageDto>> GetMessagesAsync(Guid userId, Guid conversationId, CancellationToken cancellationToken = default) =>
        dbContext.ConversationMessages.AsNoTracking()
            .Where(x => x.UserId == userId && x.ConversationId == conversationId)
            .OrderBy(x => x.CreatedAt).ThenBy(x => x.Id)
            .Select(ConversationMapper.ToMessageDtoExpression)
            .ToListAsync(cancellationToken);

    public async Task<ConversationMessageDto?> AddMessageAsync(Guid userId, CreateConversationMessageDto dto, CancellationToken cancellationToken = default)
    {
        var conversation = await dbContext.Conversations.FirstOrDefaultAsync(x => x.UserId == userId && x.Id == dto.ConversationId, cancellationToken);
        if (conversation is null)
        {
            return null;
        }

        var entity = dto.ToEntity(userId);
        dbContext.ConversationMessages.Add(entity);
        conversation.LastMessageAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<bool> CompleteMessageAsync(Guid userId, Guid messageId, CompleteConversationMessageDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.ConversationMessages.FirstOrDefaultAsync(x => x.UserId == userId && x.Id == messageId, cancellationToken);
        if (entity is null)
        {
            return false;
        }

        dto.ApplyTo(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> MarkExternalContentAsync(Guid userId, Guid conversationId, CancellationToken cancellationToken = default) =>
        await dbContext.Conversations.Where(x => x.UserId == userId && x.Id == conversationId)
            .ExecuteUpdateAsync(x => x.SetProperty(c => c.HasExternalContent, true), cancellationToken) > 0;

    public async Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        // Søgeindeksene først med én sætning hver (AddMemorySearch har ingen triggere ved sletning).
        var userKey = Key(userId);
        await dbContext.Database.ExecuteSqlAsync($"""DELETE FROM "ConversationMessageSearch" WHERE "UserId" = {userKey}""", cancellationToken);
        await dbContext.Database.ExecuteSqlAsync($"""DELETE FROM "ConversationSummarySearch" WHERE "UserId" = {userKey}""", cancellationToken);
        await dbContext.ConversationMessages.Where(x => x.UserId == userId).ExecuteDeleteAsync(cancellationToken);
        return await dbContext.Conversations.Where(x => x.UserId == userId).ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<ConversationHistoryDto> GetHistoryAsync(Guid userId, int skip, int take, bool includeProjects = false,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Conversations.AsNoTracking()
            .Where(x => x.UserId == userId && !x.IsTemporary && x.LastMessageAt != null && (includeProjects || x.ProjectLink == null));
        return new ConversationHistoryDto
        {
            TotalCount = await query.CountAsync(cancellationToken),
            Items = await query.OrderByDescending(x => x.LastMessageAt).ThenByDescending(x => x.Id)
                .Skip(Math.Max(0, skip)).Take(Math.Clamp(take, 1, MaxPageSize))
                .Select(ConversationMapper.ToListItemDtoExpression)
                .ToListAsync(cancellationToken)
        };
    }

    public async Task<int> DeleteAllOutsideProjectsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var ids = await dbContext.Conversations.AsNoTracking()
            .Where(x => x.UserId == userId && x.ProjectLink == null)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);
        await DeleteConversationsAsync(ids, cancellationToken);
        return ids.Count;
    }

    public async Task<List<ConversationHitDto>> SearchAsync(Guid userId, string text, int take, Guid? excludeConversationId = null,
        AiQueryVectorDto? vector = null, CancellationToken cancellationToken = default)
    {
        if (take <= 0)
        {
            return [];
        }

        // Beskederne med et uddrag omkring ordene og titlen og resuméet, der vægtes højere. Kolonnerne er MessageId, ConversationId,
        // UserId, Content og ConversationId, UserId, Title, Summary. bm25 er negativ: lavere er bedre.
        var query = DocumentSearchQuery.Build(text);
        var userKey = Key(userId);
        var candidates = take * 10;
        var best = new Dictionary<Guid, ConversationSearchRowDto>();
        if (query is not null)
        {
            var messageRows = await dbContext.Database.SqlQuery<ConversationSearchRowDto>($"""
                SELECT "ConversationId", bm25("ConversationMessageSearch") AS "Score",
                       snippet("ConversationMessageSearch", 3, '', '', ' … ', 16) AS "Excerpt"
                FROM "ConversationMessageSearch"
                WHERE "ConversationMessageSearch" MATCH {query} AND "UserId" = {userKey}
                ORDER BY "Score"
                LIMIT {candidates}
                """).ToListAsync(cancellationToken);
            var summaryRows = await dbContext.Database.SqlQuery<ConversationSearchRowDto>($"""
                SELECT "ConversationId", bm25("ConversationSummarySearch", 0.0, 0.0, 2.0, 1.5) AS "Score", NULL AS "Excerpt"
                FROM "ConversationSummarySearch"
                WHERE "ConversationSummarySearch" MATCH {query} AND "UserId" = {userKey}
                ORDER BY "Score"
                LIMIT {candidates}
                """).ToListAsync(cancellationToken);
            foreach (var row in messageRows.Concat(summaryRows))
            {
                var id = Guid.Parse(row.ConversationId);
                if (!best.TryGetValue(id, out var current) || row.Score < current.Score)
                {
                    best[id] = new ConversationSearchRowDto { ConversationId = row.ConversationId, Score = row.Score, Excerpt = row.Excerpt ?? current?.Excerpt };
                }
                else if (current.Excerpt is null && row.Excerpt is not null)
                {
                    current.Excerpt = row.Excerpt;
                }
            }
        }

        var keywordIds = best.Where(x => x.Key != excludeConversationId).OrderBy(x => x.Value.Score).Select(x => x.Key).ToList();
        var similar = vector is null ? [] : await SimilarAsync(userId, vector, candidates, excludeConversationId, cancellationToken);
        var ids = keywordIds.Union(similar.Select(x => x.Id)).ToList();
        if (ids.Count == 0)
        {
            return [];
        }

        var hits = await dbContext.Conversations.AsNoTracking()
            .Where(x => x.UserId == userId && ids.Contains(x.Id) && !x.IsTemporary)
            .Select(x => new ConversationHitDto
            {
                Id = x.Id,
                Title = x.Title,
                Summary = x.Summary,
                LastMessageAt = x.LastMessageAt ?? x.CreatedAt,
                HasExternalContent = x.HasExternalContent,
                ProjectId = x.ProjectLink != null ? x.ProjectLink.ProjectId : null,
                ProjectName = x.ProjectLink != null ? dbContext.Projects.Where(p => p.Id == x.ProjectLink.ProjectId).Select(p => p.Name).FirstOrDefault() : null
            })
            .ToListAsync(cancellationToken);

        // Lavere er bedre: bm25 uden vektor, ellers den vendte score fra Reciprocal Rank Fusion (step 25).
        var found = hits.Select(x => x.Id).ToHashSet();
        var fused = vector is null ? null : VectorMath.Fuse(keywordIds.Where(found.Contains).ToList(), similar.Select(x => x.Id).Where(found.Contains).ToList());
        foreach (var hit in hits)
        {
            var row = best.GetValueOrDefault(hit.Id);
            hit.Score = fused is null ? row!.Score : -fused[hit.Id];
            hit.Excerpt = row?.Excerpt;
        }

        return hits.OrderBy(x => x.Score).ThenByDescending(x => x.LastMessageAt).Take(take).ToList();
    }

    /// <summary>Samtalerne, hvis embedding (titel og resumé) ligner vektoren mest, uden midlertidige samtaler og excludeConversationId.</summary>
    private async Task<List<(Guid Id, float Similarity)>> SimilarAsync(Guid userId, AiQueryVectorDto vector, int take, Guid? excludeConversationId,
        CancellationToken cancellationToken)
    {
        var stored = await dbContext.ConversationEmbeddings.AsNoTracking()
            .Where(x => x.UserId == userId && x.Model == vector.Model && !x.Conversation!.IsTemporary &&
                        (excludeConversationId == null || x.ConversationId != excludeConversationId.Value))
            .Select(x => new { x.ConversationId, x.Vector })
            .ToListAsync(cancellationToken);
        return VectorMath.Rank(stored.Select(x => (x.ConversationId, x.Vector)), vector.Values, vector.MinSimilarity, take);
    }

    public async Task<List<(Guid Id, string Text)>> GetPendingEmbeddingsAsync(string model, int maxChars, int take,
        CancellationToken cancellationToken = default)
    {
        var rows = await dbContext.Conversations.AsNoTracking()
            .Where(x => !x.IsTemporary && x.Summary != null && !dbContext.ConversationEmbeddings.Any(e => e.ConversationId == x.Id && e.Model == model))
            .OrderByDescending(x => x.Id)
            .Take(take)
            .Select(x => new { x.Id, x.Title, x.Summary })
            .ToListAsync(cancellationToken);
        return rows.Select(x => (x.Id, ConversationMapper.EmbeddingText(x.Title, x.Summary, maxChars))).ToList();
    }

    public async Task<int> SaveEmbeddingsAsync(string model, int maxChars, IReadOnlyList<(Guid Id, string Text, float[] Vector)> vectors,
        CancellationToken cancellationToken = default)
    {
        if (vectors.Count == 0)
        {
            return 0;
        }

        // Kun samtaler, der stadig findes med samme titel og resumé som det, vektoren er beregnet ud fra.
        var ids = vectors.Select(x => x.Id).ToList();
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var current = await dbContext.Conversations.AsNoTracking()
            .Where(x => ids.Contains(x.Id) && !x.IsTemporary && x.Summary != null)
            .Select(x => new { x.Id, x.UserId, x.Title, x.Summary })
            .ToDictionaryAsync(x => x.Id, cancellationToken);
        var saved = vectors.Where(x => current.TryGetValue(x.Id, out var row) && ConversationMapper.EmbeddingText(row.Title, row.Summary, maxChars) == x.Text)
            .ToList();
        var savedIds = saved.Select(x => x.Id).ToList();
        await dbContext.ConversationEmbeddings.Where(x => savedIds.Contains(x.ConversationId)).ExecuteDeleteAsync(cancellationToken);
        dbContext.ConversationEmbeddings.AddRange(saved.Select(x => new ConversationEmbedding
        {
            ConversationId = x.Id,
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
        var summarized = dbContext.Conversations.Where(x => !x.IsTemporary && x.Summary != null);
        return (await summarized.CountAsync(x => dbContext.ConversationEmbeddings.Any(e => e.ConversationId == x.Id && e.Model == model), cancellationToken),
            await summarized.CountAsync(cancellationToken));
    }

    public async Task<bool> SetProjectAsync(Guid userId, Guid id, Guid? projectId, CancellationToken cancellationToken = default)
    {
        var conversation = await dbContext.Conversations.Include(x => x.ProjectLink)
            .FirstOrDefaultAsync(x => x.UserId == userId && x.Id == id, cancellationToken);
        if (conversation is null)
        {
            return false;
        }

        if (conversation.ProjectLink?.ProjectId == projectId)
        {
            return true;
        }

        if (conversation.ProjectLink is { } link)
        {
            dbContext.ConversationProjects.Remove(link);
        }

        if (projectId is { } project)
        {
            dbContext.ConversationProjects.Add(new ConversationProject { ConversationId = id, ProjectId = project });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public Task<List<ConversationListItemDto>> GetForProjectAsync(Guid userId, Guid projectId, int take, CancellationToken cancellationToken = default) =>
        dbContext.Conversations.AsNoTracking()
            .Where(x => x.UserId == userId && !x.IsTemporary && x.LastMessageAt != null && x.ProjectLink != null && x.ProjectLink.ProjectId == projectId)
            .OrderByDescending(x => x.LastMessageAt).ThenByDescending(x => x.Id)
            .Take(Math.Clamp(take, 1, MaxPageSize))
            .Select(ConversationMapper.ToListItemDtoExpression)
            .ToListAsync(cancellationToken);

    public async Task<Dictionary<Guid, int>> CountByProjectAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await dbContext.Conversations.AsNoTracking()
            .Where(x => x.UserId == userId && !x.IsTemporary && x.LastMessageAt != null && x.ProjectLink != null)
            .GroupBy(x => x.ProjectLink!.ProjectId)
            .Select(x => new { ProjectId = x.Key, Count = x.Count() })
            .ToDictionaryAsync(x => x.ProjectId, x => x.Count, cancellationToken);

    public async Task<bool> DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        if (!await dbContext.Conversations.AnyAsync(x => x.UserId == userId && x.Id == id, cancellationToken))
        {
            return false;
        }

        await DeleteConversationsAsync([id], cancellationToken);
        return true;
    }

    public Task<List<PendingConversationDto>> GetPendingProcessingAsync(DateTime idleBefore, int take, CancellationToken cancellationToken = default) =>
        dbContext.Conversations.AsNoTracking()
            .Where(x => x.LastMessageAt != null && x.LastMessageAt < idleBefore && (x.ProcessedAt == null || x.ProcessedAt < x.LastMessageAt))
            .OrderBy(x => x.LastMessageAt)
            .Take(take)
            .Select(x => new PendingConversationDto
            {
                Id = x.Id,
                UserId = x.UserId,
                IsTemporary = x.IsTemporary,
                LastMessageAt = x.LastMessageAt!.Value,
                ProcessedAt = x.ProcessedAt
            })
            .ToListAsync(cancellationToken);

    public async Task<bool> SetProcessedAsync(Guid userId, Guid id, string? summary, DateTime processedAt, CancellationToken cancellationToken = default)
    {
        var trimmed = summary is null ? null : summary.Length > MaxSummaryLength ? summary[..MaxSummaryLength] : summary;
        if (trimmed is not null)
        {
            // Et nyt resumé: embeddingen passer ikke længere og beregnes igen af EmbeddingWorker (step 25).
            await dbContext.ConversationEmbeddings.Where(x => x.UserId == userId && x.ConversationId == id && x.Conversation!.Summary != trimmed)
                .ExecuteDeleteAsync(cancellationToken);
        }

        var rows = summary is null
            ? await dbContext.Conversations.Where(x => x.UserId == userId && x.Id == id)
                .ExecuteUpdateAsync(x => x.SetProperty(c => c.ProcessedAt, processedAt), cancellationToken)
            : await dbContext.Conversations.Where(x => x.UserId == userId && x.Id == id)
                .ExecuteUpdateAsync(x => x.SetProperty(c => c.ProcessedAt, processedAt).SetProperty(c => c.Summary, trimmed), cancellationToken);
        return rows > 0;
    }

    public Task<List<PendingProjectBriefDto>> GetPendingBriefsAsync(DateTime idleBefore, int take, CancellationToken cancellationToken = default) =>
        dbContext.ConversationProjects.AsNoTracking()
            .Join(dbContext.Conversations, link => link.ConversationId, conversation => conversation.Id, (link, conversation) => new { link, conversation })
            .Where(x => !x.conversation.IsTemporary && x.conversation.LastMessageAt != null && x.conversation.LastMessageAt < idleBefore &&
                        (x.link.BriefProcessedAt == null || x.link.BriefProcessedAt < x.conversation.LastMessageAt))
            .OrderBy(x => x.conversation.LastMessageAt)
            .Take(take)
            .Select(x => new PendingProjectBriefDto
            {
                ConversationId = x.conversation.Id,
                UserId = x.conversation.UserId,
                ProjectId = x.link.ProjectId,
                LastMessageAt = x.conversation.LastMessageAt!.Value,
                BriefProcessedAt = x.link.BriefProcessedAt
            })
            .ToListAsync(cancellationToken);

    public async Task<bool> SetBriefProcessedAsync(Guid userId, Guid id, Guid projectId, DateTime processedAt, CancellationToken cancellationToken = default) =>
        await dbContext.ConversationProjects
            .Where(x => x.ConversationId == id && x.ProjectId == projectId && dbContext.Conversations.Any(c => c.Id == id && c.UserId == userId))
            .ExecuteUpdateAsync(x => x.SetProperty(link => link.BriefProcessedAt, processedAt), cancellationToken) > 0;

    public async Task<int> DeleteTemporaryBeforeAsync(DateTime before, CancellationToken cancellationToken = default)
    {
        var ids = await dbContext.Conversations.AsNoTracking()
            .Where(x => x.IsTemporary && (x.LastMessageAt ?? x.CreatedAt) < before)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);
        await DeleteConversationsAsync(ids, cancellationToken);
        return ids.Count;
    }

    // Samtalerne med beskeder og deres rækker i søgeindeksene. Hukommelse fra samtalen mister kun sin kilde (SET NULL).
    private async Task DeleteConversationsAsync(List<Guid> ids, CancellationToken cancellationToken)
    {
        if (ids.Count == 0)
        {
            return;
        }

        foreach (var id in ids)
        {
            var key = Key(id);
            await dbContext.Database.ExecuteSqlAsync($"""DELETE FROM "ConversationMessageSearch" WHERE "ConversationId" = {key}""", cancellationToken);
            await dbContext.Database.ExecuteSqlAsync($"""DELETE FROM "ConversationSummarySearch" WHERE "ConversationId" = {key}""", cancellationToken);
        }

        await dbContext.ConversationMessages.Where(x => ids.Contains(x.ConversationId)).ExecuteDeleteAsync(cancellationToken);
        await dbContext.Conversations.Where(x => ids.Contains(x.Id)).ExecuteDeleteAsync(cancellationToken);
    }

    // Guid gemmes som tekst med store bogstaver i SQLite.
    private static string Key(Guid id) => id.ToString().ToUpperInvariant();
}
