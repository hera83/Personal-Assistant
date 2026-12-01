using api.Data.Models;
using api.Managers.Meetings.Dtos;
using api.Repositories.Meetings.Dtos;
using api.Repositories.TranscriptSegments.Dtos;

namespace api.Dtos.Meetings;

public static class MeetingsMapper
{
    public static NewMeetingDto ToNewMeetingDto(this CreateMeetingsRequestDto request) => new()
    {
        Title = request.Title,
        Participants = request.Participants.Select(ToParticipant).ToList(),
        ConsentConfirmed = request.ConsentConfirmed,
        ProjectId = request.ProjectId
    };

    public static NewMeetingDto ToNewMeetingDto(this UpdateMeetingsRequestDto request) => new()
    {
        Title = request.Title,
        Participants = request.Participants.Select(ToParticipant).ToList(),
        ProjectId = request.ProjectId
    };

    public static MeetingMarkerKind ToMarkerKind(this AddMarkerMeetingsRequestDto request) => Enum.Parse<MeetingMarkerKind>(request.Kind);

    public static T Fill<T>(this MeetingDetailsDto details, T dto) where T : GetByIdMeetingsResponseDto
    {
        var meeting = details.Meeting;
        dto.Id = meeting.Id;
        dto.Title = meeting.Title;
        dto.Status = meeting.Status.ToString();
        dto.ConsentConfirmedAt = meeting.ConsentConfirmedAt;
        dto.StartedAt = meeting.StartedAt;
        dto.EndedAt = meeting.EndedAt;
        dto.DurationMs = details.DurationMs;
        dto.Live = details.Live;
        dto.FolderId = meeting.FolderId;
        dto.FolderPath = details.FolderPath;
        dto.TranscriptFileId = meeting.TranscriptFileId;
        dto.Audio = details.Audio?.ToItem();
        dto.Participants = meeting.Participants.Select(x => new MeetingParticipantItemDto { Name = x.Name, Email = x.Email }).ToList();
        dto.Notes = meeting.Notes.Select(x => x.Fill(new MeetingNoteItemDto())).ToList();
        dto.Markers = meeting.Markers.Select(x => x.Fill(new MeetingMarkerItemDto())).ToList();
        dto.Segments = details.Segments.Select(ToItem).ToList();
        dto.ProjectId = meeting.ProjectId;
        return dto;
    }

    public static T Fill<T>(this MeetingSummaryDto summary, T dto) where T : MeetingItemDto
    {
        dto.Id = summary.Id;
        dto.Title = summary.Title;
        dto.Status = summary.Status.ToString();
        dto.StartedAt = summary.StartedAt;
        dto.EndedAt = summary.EndedAt;
        dto.DurationMs = summary.DurationMs;
        dto.ParticipantCount = summary.ParticipantCount;
        dto.Audio = summary.Audio?.ToItem();
        dto.CreatedAt = summary.CreatedAt;
        dto.ReportStatus = summary.ReportStatus?.ToString();
        dto.ReportReviewed = summary.ReportReviewed;
        dto.ProjectId = summary.ProjectId;
        return dto;
    }

    public static T Fill<T>(this MeetingNoteDto note, T dto) where T : MeetingNoteItemDto
    {
        dto.Id = note.Id;
        dto.Text = note.Text;
        dto.AtMs = note.AtMs;
        dto.CreatedAt = note.CreatedAt;
        return dto;
    }

    public static T Fill<T>(this MeetingMarkerDto marker, T dto) where T : MeetingMarkerItemDto
    {
        dto.Id = marker.Id;
        dto.Kind = marker.Kind.ToString();
        dto.AtMs = marker.AtMs;
        dto.Text = marker.Text;
        dto.CreatedAt = marker.CreatedAt;
        return dto;
    }

    public static GetAudioOverviewMeetingsResponseDto ToGetAudioOverviewMeetingsResponseDto(this MeetingAudioOverviewDto overview) => new()
    {
        Items = overview.Items.Select(x => x.Fill(new MeetingItemDto())).ToList(),
        TotalBytes = overview.TotalBytes
    };

    private static MeetingAudioItemDto ToItem(this MeetingAudioDto audio) =>
        new() { FileId = audio.FileId, Name = audio.Name, SizeBytes = audio.SizeBytes, InTrash = audio.InTrash };

    private static TranscriptSegmentItemDto ToItem(TranscriptSegmentDto segment) => new()
    {
        Id = segment.Id,
        StartMs = segment.StartMs,
        EndMs = segment.EndMs,
        Text = segment.Text,
        Speaker = segment.Speaker.ToString()
    };

    private static MeetingParticipantDto ToParticipant(MeetingParticipantItemDto item) => new() { Name = item.Name, Email = item.Email };
}
