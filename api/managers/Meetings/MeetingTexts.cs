using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using api.Data.Models;
using api.Repositories.Meetings.Dtos;
using api.Repositories.TranscriptSegments.Dtos;

namespace api.Managers.Meetings;

/// <summary>Navne og tekster til mødets mappe og filer: mappens navn, tidspunkter og transskriptionen som Markdown. Ren hjælper.</summary>
public static partial class MeetingTexts
{
    public const string AudioFileName = "Optagelse.ogg";
    public const string AudioContentType = "audio/ogg";
    public const string TranscriptFileName = "Transskription.md";
    public const int MaxTitleLength = 200;

    private static readonly CultureInfo Danish = CultureInfo.GetCultureInfo("da-DK");

    /// <summary>Mappens navn: datoen og titlen, fx "2026-11-26 Projektmøde", uden tegn, der ikke må stå i et navn.</summary>
    public static string FolderName(DateTime localDate, string title)
    {
        var clean = string.Join(' ', NotAllowed().Replace(title, " ").Split(' ', StringSplitOptions.RemoveEmptyEntries)).Trim('.', ' ');
        var name = $"{localDate:yyyy-MM-dd} {clean}".Trim();
        return name.Length <= 120 ? name : name[..120].TrimEnd();
    }

    /// <summary>Et tidspunkt i optagelsen, fx "00:12:05".</summary>
    public static string Timestamp(long ms) => TimeSpan.FromMilliseconds(Math.Max(0, ms)).ToString(@"hh\:mm\:ss", CultureInfo.InvariantCulture);

    /// <summary>Hvornår mødet startede, på dansk, fx "26. november 2026 kl. 14.05".</summary>
    public static string StartedText(DateTime startedUtc, TimeZoneInfo zone) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(startedUtc, DateTimeKind.Utc), zone).ToString("d. MMMM yyyy 'kl.' HH.mm", Danish);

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

    /// <summary>Transskriptionen som linjer med tidspunkter til værktøjet Hent transskription. Assistentens svar har dens navn foran.</summary>
    public static string TranscriptLines(IEnumerable<TranscriptSegmentDto> segments, string assistantName)
    {
        var text = new StringBuilder();
        foreach (var segment in segments)
        {
            text.Append('[').Append(Timestamp(segment.StartMs)).Append("] ");
            if (segment.Speaker == TranscriptSpeaker.Assistant)
            {
                text.Append(assistantName).Append(": ");
            }

            text.Append(segment.Text.Replace("\r\n", " ").Replace('\n', ' ')).Append('\n');
        }

        return text.ToString();
    }

    /// <summary>Transskriptionen som Markdown med titel, dato, deltagere, markeringer, noter og afsnit med tidspunkter.</summary>
    public static string TranscriptMarkdown(MeetingDto meeting, IReadOnlyList<TranscriptSegmentDto> segments, string assistantName, TimeZoneInfo zone)
    {
        var text = new StringBuilder();
        text.Append("# ").Append(meeting.Title).Append("\n\n");
        if (meeting.StartedAt is { } started)
        {
            text.Append(StartedText(started, zone)).Append(", ").Append(Timestamp(meeting.DurationMs)).Append("\n\n");
        }

        if (meeting.Participants.Count > 0)
        {
            text.Append("Deltagere: ").Append(string.Join(", ", meeting.Participants.Select(x => x.Name))).Append("\n\n");
        }

        if (meeting.Markers.Count > 0)
        {
            text.Append("## Markeringer\n\n");
            foreach (var marker in meeting.Markers)
            {
                text.Append("- ").Append(Timestamp(marker.AtMs)).Append(' ').Append(marker.Kind == MeetingMarkerKind.Decision ? "Beslutning" : "Opgave");
                if (!string.IsNullOrWhiteSpace(marker.Text))
                {
                    text.Append(": ").Append(marker.Text);
                }

                text.Append('\n');
            }

            text.Append('\n');
        }

        if (meeting.Notes.Count > 0)
        {
            text.Append("## Noter\n\n");
            foreach (var note in meeting.Notes)
            {
                text.Append("- ");
                if (note.AtMs is { } at)
                {
                    text.Append(Timestamp(at)).Append(' ');
                }

                text.Append(note.Text.Replace("\r\n", "\n").Replace("\n", " ")).Append('\n');
            }

            text.Append('\n');
        }

        text.Append("## Transskription\n\n");
        if (segments.Count == 0)
        {
            text.Append("(Intet blev transskriberet.)\n");
        }

        foreach (var segment in segments)
        {
            text.Append("**[").Append(Timestamp(segment.StartMs)).Append("]** ");
            if (segment.Speaker == TranscriptSpeaker.Assistant)
            {
                text.Append('*').Append(assistantName).Append(":* ");
            }

            text.Append(segment.Text).Append("\n\n");
        }

        return text.ToString().TrimEnd() + "\n";
    }

    [GeneratedRegex(@"[^\p{L}\p{N} ._,()&+'-]")]
    private static partial Regex NotAllowed();
}
