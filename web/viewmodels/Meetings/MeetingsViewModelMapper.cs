using System.Globalization;
using System.Net.Mail;
using web.Extensions;
using web.Services.AssistantApi.Dtos.Meetings;
using web.Services.AssistantApi.Dtos.Projects;
using web.ViewModels.Projects;

namespace web.ViewModels.Meetings;

public static partial class MeetingsViewModelMapper
{
    public const int MaxParticipants = 50;
    private const int MaxNameLength = 200;
    private const int MaxEmailLength = 320;

    public static IndexMeetingsViewModel ToIndexMeetingsViewModel(this List<MeetingListItemDto> meetings, long audioTotalBytes,
        IReadOnlyDictionary<Guid, string> projectNames, string? message, string? error) => new()
    {
        Items = meetings.Select(x => x.ToMeetingRowViewModel(projectNames)).ToList(),
        AudioTotalText = audioTotalBytes.ToByteSizeDisplay(),
        Message = message,
        Error = error
    };

    public static AudioMeetingsViewModel ToAudioMeetingsViewModel(this MeetingAudioOverviewDto overview, string? message, string? error) => new()
    {
        Items = overview.Items.Select(x => x.ToMeetingRowViewModel()).ToList(),
        TotalText = overview.TotalBytes.ToByteSizeDisplay(),
        Message = message,
        Error = error
    };

    /// <summary>En række på listen. projectNames giver projektets navn, når mødet hører til et projekt (step 18).</summary>
    public static MeetingRowViewModel ToMeetingRowViewModel(this MeetingListItemDto meeting, IReadOnlyDictionary<Guid, string>? projectNames = null)
    {
        var (kind, label) = Status(meeting.Status);
        return new MeetingRowViewModel
        {
            Id = meeting.Id,
            Title = meeting.Title,
            StatusKind = kind,
            StatusLabel = label,
            WhenText = meeting.StartedAt?.ToLocalDisplay() ?? "Oprettet " + meeting.CreatedAt.ToLocalDisplay(),
            DurationText = meeting.StartedAt is null ? "–" : Duration(meeting.DurationMs),
            ParticipantsText = meeting.ParticipantCount switch { 0 => "Ingen deltagere", 1 => "1 deltager", var n => $"{n} deltagere" },
            AudioSizeText = meeting.Audio is { InTrash: false } audio ? audio.SizeBytes.ToByteSizeDisplay() : null,
            IsStopped = meeting.Status == MeetingStatuses.Stopped,
            ReportLabel = ReportListLabel(meeting.ReportStatus, meeting.ReportReviewed).Label,
            ReportClass = ReportListLabel(meeting.ReportStatus, meeting.ReportReviewed).Class,
            ProjectName = meeting.ProjectId is { } projectId && projectNames?.TryGetValue(projectId, out var name) == true ? name : null
        };
    }

    public static DetailsMeetingsViewModel ToDetailsMeetingsViewModel(this MeetingDto meeting, string assistantName, string? message, string? error)
    {
        var (kind, label) = Status(meeting.Status);
        return new DetailsMeetingsViewModel
        {
            Id = meeting.Id,
            Title = meeting.Title,
            StatusKind = kind,
            StatusLabel = label,
            WhenText = meeting.StartedAt?.ToLocalDisplay() ?? "Ikke startet",
            DurationText = Duration(meeting.DurationMs),
            Participants = meeting.Participants.Select(ToParticipant).ToList(),
            // En optagelse, der blev afbrudt, før der kom lyd, er en tom fil, som afspilleren ikke kan læse.
            HasAudio = meeting.Audio is { InTrash: false, SizeBytes: > 0 },
            AudioInTrash = meeting.Audio is { InTrash: true },
            AudioSizeText = meeting.Audio?.SizeBytes.ToByteSizeDisplay(),
            FolderId = meeting.FolderId,
            FolderPath = meeting.FolderPath,
            ProjectId = meeting.ProjectId,
            TranscriptFileId = meeting.TranscriptFileId,
            NotStopped = meeting.Status != MeetingStatuses.Stopped,
            Segments = meeting.Segments.Select(x => ToSegment(x, assistantName)).ToList(),
            Markers = meeting.Markers.Select(ToMeetingMarkerViewModel).ToList(),
            Notes = meeting.Notes.Select(ToMeetingNoteViewModel).ToList(),
            Message = message,
            Error = error
        };
    }

    public static EditMeetingsViewModel ToEditMeetingsViewModel(this MeetingDto meeting, List<ProjectDto> projects) => new EditMeetingsViewModel
    {
        Id = meeting.Id,
        Title = meeting.Title,
        Participants = ToParticipantsText(meeting.Participants),
        ProjectId = meeting.ProjectId
    }.Refill(projects);

    /// <summary>Valgene til feltet Projekt, også når formularen vises igen med en fejl (controllers.md regel 33).</summary>
    public static NewMeetingsViewModel Refill(this NewMeetingsViewModel model, List<ProjectDto> projects)
    {
        model.ProjectOptions = ProjectsViewModelMapper.ProjectOptions(projects, model.ProjectId);
        return model;
    }

    public static EditMeetingsViewModel Refill(this EditMeetingsViewModel model, List<ProjectDto> projects)
    {
        model.ProjectOptions = ProjectsViewModelMapper.ProjectOptions(projects, model.ProjectId);
        return model;
    }

    /// <summary>Projektet, mødet hører til (step 18): navnet øverst og mappen, leverancer gemmes i som standard.</summary>
    public static DetailsMeetingsViewModel WithProject(this DetailsMeetingsViewModel model, ProjectDto? project)
    {
        model.ProjectName = project?.Name;
        model.ProjectFolderPath = project?.FolderPath;
        return model;
    }

    public static CreateMeetingRequestDto ToCreateMeetingRequestDto(this NewMeetingsViewModel model, List<MeetingParticipantDto> participants) => new()
    {
        Title = model.Title.Trim(),
        Participants = participants,
        ConsentConfirmed = model.ConsentConfirmed,
        ProjectId = model.ProjectId
    };

    public static UpdateMeetingRequestDto ToUpdateMeetingRequestDto(this EditMeetingsViewModel model, List<MeetingParticipantDto> participants) => new()
    {
        Title = model.Title.Trim(),
        Participants = participants,
        ProjectId = model.ProjectId
    };

    public static AddMeetingNoteRequestDto ToAddMeetingNoteRequestDto(this AddNoteMeetingsViewModel model) => new()
    {
        Text = model.Text.Trim(),
        AtMs = model.AtMs
    };

    public static AddMeetingMarkerRequestDto ToAddMeetingMarkerRequestDto(this AddMarkerMeetingsViewModel model) => new()
    {
        Kind = model.Kind == "task" ? MeetingMarkerKinds.Task : MeetingMarkerKinds.Decision,
        AtMs = model.AtMs,
        Text = string.IsNullOrWhiteSpace(model.Text) ? null : model.Text.Trim()
    };

    public static MeetingMarkerViewModel ToMeetingMarkerViewModel(this MeetingMarkerDto marker) => new()
    {
        Id = marker.Id,
        Kind = marker.Kind == MeetingMarkerKinds.Task ? "task" : "decision",
        KindLabel = marker.Kind == MeetingMarkerKinds.Task ? "Opgave" : "Beslutning",
        AtMs = marker.AtMs,
        Timestamp = Timestamp(marker.AtMs),
        Seconds = Seconds(marker.AtMs),
        Text = marker.Text
    };

    public static MeetingNoteViewModel ToMeetingNoteViewModel(this MeetingNoteDto note) => new()
    {
        Id = note.Id,
        Text = note.Text,
        AtMs = note.AtMs,
        Timestamp = note.AtMs is { } at ? Timestamp(at) : null,
        Seconds = note.AtMs is { } seconds ? Seconds(seconds) : null
    };

    /// <summary>
    /// Deltagerne fra tekstfeltet: én pr. linje som "Navn" eller "Navn &lt;e-mail&gt;" (eller "Navn, e-mail"). Fejlen er null, når alle
    /// linjer er gyldige.
    /// </summary>
    public static (List<MeetingParticipantDto> Participants, string? Error) ParseParticipants(string? text)
    {
        var participants = new List<MeetingParticipantDto>();
        foreach (var raw in (text ?? string.Empty).Replace("\r\n", "\n").Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length == 0)
            {
                continue;
            }

            string name;
            string? email = null;
            var open = line.IndexOf('<');
            var close = line.LastIndexOf('>');
            var comma = line.LastIndexOf(',');
            if (open >= 0 && close > open)
            {
                name = line[..open];
                email = line[(open + 1)..close].Trim();
            }
            else if (comma > 0 && line[(comma + 1)..].Contains('@'))
            {
                name = line[..comma];
                email = line[(comma + 1)..].Trim();
            }
            else
            {
                name = line;
            }

            name = name.Trim(' ', ',', ';', '"');
            if (email is { Length: 0 })
            {
                email = null;
            }

            if (name.Length == 0)
            {
                name = email ?? string.Empty;
            }

            if (name.Length > MaxNameLength)
            {
                return ([], $"Et navn må højst være {MaxNameLength} tegn: {name[..40]} …");
            }

            if (email is not null && (email.Length > MaxEmailLength || !MailAddress.TryCreate(email, out var address) || address.Address != email))
            {
                return ([], $"E-mailen »{email}« er ikke gyldig. Skriv fx Anna Hansen <anna@firma.dk>.");
            }

            participants.Add(new MeetingParticipantDto { Name = name, Email = email });
        }

        return participants.Count > MaxParticipants ? ([], $"Højst {MaxParticipants} deltagere.") : (participants, null);
    }

    /// <summary>Deltagerne som tekst til feltet: én pr. linje, med e-mailen i &lt;&gt;.</summary>
    public static string ToParticipantsText(IEnumerable<MeetingParticipantDto> participants) =>
        string.Join("\n", participants.Select(x => x.Email is null ? x.Name : $"{x.Name} <{x.Email}>"));

    /// <summary>Et tidspunkt i optagelsen, fx "00:12:05".</summary>
    public static string Timestamp(long ms) => TimeSpan.FromMilliseconds(Math.Max(0, ms)).ToString(@"hh\:mm\:ss", CultureInfo.InvariantCulture);

    /// <summary>Sekunder med punktum til afspilleren.</summary>
    public static string Seconds(long ms) => (Math.Max(0, ms) / 1000.0).ToString("0.###", CultureInfo.InvariantCulture);

    /// <summary>Mødets længde på dansk, fx "1 t 12 min", "12 min" eller "under 1 min".</summary>
    public static string Duration(long ms)
    {
        var minutes = (long)Math.Round(Math.Max(0, ms) / 60000.0, MidpointRounding.AwayFromZero);
        return minutes switch
        {
            0 => "under 1 min",
            < 60 => $"{minutes} min",
            _ => minutes % 60 == 0 ? $"{minutes / 60} t" : $"{minutes / 60} t {minutes % 60} min"
        };
    }

    /// <summary>Forbogstaverne i de to første ord, fx "ES" for Emma Sørensen og "A" for Anna.</summary>
    public static string Initials(string name) =>
        string.Concat(name.Split([' ', '-', '.'], StringSplitOptions.RemoveEmptyEntries).Take(2).Select(x => char.ToUpper(x[0], CultureInfo.GetCultureInfo("da-DK"))));

    /// <summary>Klassen og teksten til mødets status.</summary>
    public static (string Kind, string Label) Status(string status) => status switch
    {
        MeetingStatuses.Recording => ("recording", "Optager"),
        MeetingStatuses.Paused => ("paused", "Pause"),
        MeetingStatuses.Stopped => ("stopped", "Afsluttet"),
        _ => ("ready", "Ikke startet")
    };

    private static MeetingParticipantViewModel ToParticipant(MeetingParticipantDto participant) => new()
    {
        Name = participant.Name,
        Email = participant.Email,
        Initials = Initials(participant.Name)
    };

    private static TranscriptSegmentViewModel ToSegment(TranscriptSegmentDto segment, string assistantName) => new()
    {
        StartMs = segment.StartMs,
        Timestamp = Timestamp(segment.StartMs),
        Seconds = Seconds(segment.StartMs),
        Text = segment.Text,
        Speaker = segment.Speaker == "Assistant" ? assistantName : null
    };
}
