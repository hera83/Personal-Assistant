using System.Linq.Expressions;
using api.Data.Models;
using api.Repositories.TranscriptSegments.Dtos;

namespace api.Repositories.TranscriptSegments.Mappers;

public static class TranscriptSegmentMapper
{
    public static readonly Expression<Func<TranscriptSegment, TranscriptSegmentDto>> ToDtoExpression = x => new TranscriptSegmentDto
    {
        Id = x.Id,
        MeetingId = x.MeetingId,
        StartMs = x.StartMs,
        EndMs = x.EndMs,
        Text = x.Text,
        Speaker = x.Speaker,
        CreatedAt = x.CreatedAt
    };

    private static readonly Func<TranscriptSegment, TranscriptSegmentDto> CompiledToDto = ToDtoExpression.Compile();

    public static TranscriptSegmentDto ToDto(this TranscriptSegment entity) => CompiledToDto(entity);

    public static TranscriptSegment ToEntity(this CreateTranscriptSegmentDto dto, Guid userId) => new()
    {
        MeetingId = dto.MeetingId,
        UserId = userId,
        StartMs = dto.StartMs,
        EndMs = dto.EndMs,
        Text = dto.Text,
        Speaker = dto.Speaker
    };
}
