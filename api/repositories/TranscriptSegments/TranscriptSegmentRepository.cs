using api.Data;
using api.Data.Models;
using api.Repositories.TranscriptSegments.Dtos;
using api.Repositories.TranscriptSegments.Interfaces;
using api.Repositories.TranscriptSegments.Mappers;
using Microsoft.EntityFrameworkCore;

namespace api.Repositories.TranscriptSegments;

/// <summary>Mødernes transskription, ét afsnit pr. ytring med tidspunkterne i optagelsen.</summary>
public class TranscriptSegmentRepository(ApiDbContext dbContext) : ITranscriptSegmentRepository
{
    public const int MaxTextLength = 4000;

    /// <summary>Så mange afsnit læses højst, når der søges.</summary>
    private const int MaxSearchCandidates = 500;

    public async Task<TranscriptSegmentDto?> AddAsync(Guid userId, CreateTranscriptSegmentDto dto, CancellationToken cancellationToken = default)
    {
        if (!await dbContext.Meetings.AnyAsync(x => x.UserId == userId && x.Id == dto.MeetingId, cancellationToken))
        {
            return null;
        }

        var entity = dto.ToEntity(userId);
        if (entity.Text.Length > MaxTextLength)
        {
            entity.Text = entity.Text[..MaxTextLength];
        }

        dbContext.TranscriptSegments.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<bool> ReplaceParticipantSegmentsAsync(Guid userId, Guid meetingId, IReadOnlyList<CreateTranscriptSegmentDto> segments,
        CancellationToken cancellationToken = default)
    {
        if (!await dbContext.Meetings.AnyAsync(x => x.UserId == userId && x.Id == meetingId, cancellationToken))
        {
            return false;
        }

        // Ét SaveChanges, så transskriptionen aldrig står halvt erstattet. Assistentens svar bliver.
        var old = await dbContext.TranscriptSegments
            .Where(x => x.UserId == userId && x.MeetingId == meetingId && x.Speaker == TranscriptSpeaker.Participant)
            .ToListAsync(cancellationToken);
        dbContext.TranscriptSegments.RemoveRange(old);
        foreach (var segment in segments)
        {
            var entity = segment.ToEntity(userId);
            entity.MeetingId = meetingId;
            entity.Speaker = TranscriptSpeaker.Participant;
            if (entity.Text.Length > MaxTextLength)
            {
                entity.Text = entity.Text[..MaxTextLength];
            }

            dbContext.TranscriptSegments.Add(entity);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public Task<List<TranscriptSegmentDto>> GetForMeetingAsync(Guid userId, Guid meetingId, CancellationToken cancellationToken = default) =>
        dbContext.TranscriptSegments.AsNoTracking()
            .Where(x => x.UserId == userId && x.MeetingId == meetingId)
            .OrderBy(x => x.StartMs).ThenBy(x => x.CreatedAt)
            .Select(TranscriptSegmentMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public async Task<List<TranscriptHitDto>> SearchAsync(Guid userId, IReadOnlyList<string> words, int take, CancellationToken cancellationToken = default)
    {
        if (words.Count == 0 || take <= 0)
        {
            return [];
        }

        // SQLite's LIKE skelner kun ikke mellem store og små bogstaver i ASCII, så ord med æ, ø og å søges også med stort forbogstav og
        // med store bogstaver ("Økonomi", "ØKONOMI"). Afsnittene, der indeholder et af ordene, scores i hukommelsen.
        var query = dbContext.TranscriptSegments.AsNoTracking().Where(x => x.UserId == userId);
        var predicate = words.SelectMany(LikeVariants).Distinct(StringComparer.Ordinal)
            .Aggregate(query.Where(_ => false), (current, word) => current.Union(query.Where(x => EF.Functions.Like(x.Text, "%" + word + "%"))));
        var candidates = await predicate.OrderByDescending(x => x.CreatedAt).Take(MaxSearchCandidates)
            .Select(x => new { x.MeetingId, x.StartMs, x.Text })
            .ToListAsync(cancellationToken);
        return candidates
            .Select(x => new TranscriptHitDto { MeetingId = x.MeetingId, StartMs = x.StartMs, Text = x.Text, Score = words.Count(w => x.Text.Contains(w, StringComparison.OrdinalIgnoreCase)) })
            .Where(x => x.Score > 0)
            .GroupBy(x => x.MeetingId)
            .Select(g => g.OrderByDescending(x => x.Score).ThenBy(x => x.StartMs).First())
            .OrderByDescending(x => x.Score)
            .Take(take)
            .ToList();
    }

    public Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.TranscriptSegments.Where(x => x.UserId == userId).ExecuteDeleteAsync(cancellationToken);

    private static IEnumerable<string> LikeVariants(string word)
    {
        yield return word;
        if (word.Any(c => c > 127))
        {
            yield return char.ToUpperInvariant(word[0]) + word[1..];
            yield return word.ToUpperInvariant();
        }
    }
}
