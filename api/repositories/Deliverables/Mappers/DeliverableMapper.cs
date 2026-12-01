using System.Linq.Expressions;
using api.Data.Models;
using api.Repositories.Deliverables.Dtos;

namespace api.Repositories.Deliverables.Mappers;

public static class DeliverableMapper
{
    public static readonly Expression<Func<Deliverable, DeliverableDto>> ToDtoExpression = x => new DeliverableDto
    {
        Id = x.Id,
        Kind = x.Kind,
        Status = x.Status,
        MeetingId = x.MeetingId,
        MeetingTitle = x.Meeting == null ? null : x.Meeting.Title,
        ConversationId = x.ConversationId,
        ConversationTitle = x.Conversation == null ? null : x.Conversation.Title,
        FolderId = x.FolderId,
        FileName = x.FileName,
        FileId = x.FileId,
        FileInTrash = x.File != null && x.File.DeletedAt != null,
        FileSizeBytes = x.File == null ? null : x.File.SizeBytes,
        Instructions = x.Instructions,
        Model = x.Model,
        Error = x.Error,
        CreatedAt = x.CreatedAt,
        CompletedAt = x.CompletedAt
    };

    public static Deliverable ToEntity(this CreateDeliverableDto dto, Guid userId) => new()
    {
        UserId = userId,
        Kind = dto.Kind,
        Status = DeliverableStatus.Queued,
        MeetingId = dto.MeetingId,
        ConversationId = dto.ConversationId,
        FolderId = dto.FolderId,
        FileName = dto.FileName,
        Instructions = dto.Instructions
    };
}
