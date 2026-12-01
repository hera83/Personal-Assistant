using api.Data.Models;
using api.Managers.MeetingReports;
using api.Managers.MeetingReports.Dtos;
using api.Repositories.Deliverables.Dtos;

namespace api.Dtos.Deliverables;

public static class DeliverablesMapper
{
    public static T Fill<T>(this DeliverableDto deliverable, T dto) where T : DeliverableItemDto
    {
        dto.Id = deliverable.Id;
        dto.Kind = deliverable.Kind.ToString();
        dto.KindName = DeliverablePrompts.KindName(deliverable.Kind);
        dto.Status = deliverable.Status.ToString();
        dto.MeetingId = deliverable.MeetingId;
        dto.MeetingTitle = deliverable.MeetingTitle;
        dto.ConversationId = deliverable.ConversationId;
        dto.ConversationTitle = deliverable.ConversationTitle;
        dto.FolderId = deliverable.FolderId;
        dto.FileName = deliverable.FileName;
        dto.FileId = deliverable.FileId;
        dto.FileInTrash = deliverable.FileInTrash;
        dto.FileSizeBytes = deliverable.FileSizeBytes;
        dto.Instructions = deliverable.Instructions;
        dto.Model = deliverable.Model;
        dto.Error = deliverable.Error;
        dto.CreatedAt = deliverable.CreatedAt;
        dto.CompletedAt = deliverable.CompletedAt;
        return dto;
    }

    public static NewDeliverableDto ToNewDeliverableDto(this CreateDeliverablesRequestDto request) => new()
    {
        Kind = Enum.Parse<DeliverableKind>(request.Kind),
        MeetingId = request.MeetingId,
        ConversationId = request.ConversationId,
        FolderId = request.FolderId,
        FolderPath = request.FolderPath,
        Instructions = request.Instructions
    };
}
