using System.Linq.Expressions;
using api.Data.Models;
using api.Repositories.Meetings.Dtos;

namespace api.Repositories.Meetings.Mappers;

public static class MeetingMapper
{
    public static readonly Expression<Func<Meeting, MeetingDto>> ToDtoExpression = x => new MeetingDto
    {
        Id = x.Id,
        Title = x.Title,
        Status = x.Status,
        ConsentConfirmedAt = x.ConsentConfirmedAt,
        StartedAt = x.StartedAt,
        EndedAt = x.EndedAt,
        DurationMs = x.DurationMs,
        FolderId = x.FolderId,
        AudioFileId = x.AudioFileId,
        TranscriptFileId = x.TranscriptFileId,
        RecordingPath = x.RecordingPath,
        RetranscriptionStatus = x.RetranscriptionStatus,
        RetranscribedAt = x.RetranscribedAt,
        RetranscriptionError = x.RetranscriptionError,
        CreatedAt = x.CreatedAt,
        ProjectId = x.ProjectId,
        Participants = x.Participants.OrderBy(p => p.Ordinal).Select(p => new MeetingParticipantDto { Name = p.Name, Email = p.Email }).ToList(),
        Notes = x.Notes.OrderBy(n => n.CreatedAt).Select(n => new MeetingNoteDto { Id = n.Id, Text = n.Text, AtMs = n.AtMs, CreatedAt = n.CreatedAt }).ToList(),
        Markers = x.Markers.OrderBy(m => m.AtMs).Select(m => new MeetingMarkerDto { Id = m.Id, Kind = m.Kind, AtMs = m.AtMs, Text = m.Text, CreatedAt = m.CreatedAt }).ToList()
    };

    public static readonly Expression<Func<Meeting, MeetingListItemDto>> ToListItemDtoExpression = x => new MeetingListItemDto
    {
        Id = x.Id,
        Title = x.Title,
        Status = x.Status,
        StartedAt = x.StartedAt,
        EndedAt = x.EndedAt,
        DurationMs = x.DurationMs,
        FolderId = x.FolderId,
        AudioFileId = x.AudioFileId,
        ParticipantCount = x.Participants.Count,
        CreatedAt = x.CreatedAt,
        ReportStatus = x.Report == null ? null : x.Report.Status,
        ReportReviewed = x.Report != null && x.Report.ReviewedAt != null,
        ProjectId = x.ProjectId
    };

    private static readonly Func<Meeting, MeetingListItemDto> CompiledToListItemDto = ToListItemDtoExpression.Compile();

    public static MeetingListItemDto ToListItemDto(this Meeting entity) => CompiledToListItemDto(entity);

    public static Meeting ToEntity(this CreateMeetingDto dto, Guid userId) => new()
    {
        UserId = userId,
        Title = dto.Title,
        FolderId = dto.FolderId,
        ProjectId = dto.ProjectId,
        ConsentConfirmedAt = dto.ConsentConfirmedAt,
        Status = MeetingStatus.Ready,
        Participants = ToParticipants(dto.Participants)
    };

    public static List<MeetingParticipant> ToParticipants(IEnumerable<MeetingParticipantDto> participants) =>
        participants.Select((p, index) => new MeetingParticipant { Name = p.Name, Email = p.Email, Ordinal = index }).ToList();

    public static MeetingNoteDto ToDto(this MeetingNote note) => new() { Id = note.Id, Text = note.Text, AtMs = note.AtMs, CreatedAt = note.CreatedAt };

    public static MeetingMarkerDto ToDto(this MeetingMarker marker) =>
        new() { Id = marker.Id, Kind = marker.Kind, AtMs = marker.AtMs, Text = marker.Text, CreatedAt = marker.CreatedAt };
}
