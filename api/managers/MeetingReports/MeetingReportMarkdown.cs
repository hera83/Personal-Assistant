using System.Globalization;
using System.Text;
using api.Data.Models;
using api.Managers.Meetings;
using api.Repositories.MeetingReports.Dtos;
using api.Repositories.Meetings.Dtos;
using api.Repositories.TaskItems.Dtos;

namespace api.Managers.MeetingReports;

/// <summary>Referatet som Markdown: Referat.md i mødets mappe og eksporten (step 16). Ren hjælper.</summary>
public static class MeetingReportMarkdown
{
    public const string FileName = "Referat.md";
    public const string ContentType = "text/markdown";

    private static readonly CultureInfo Danish = CultureInfo.GetCultureInfo("da-DK");

    /// <summary>Filnavnet ved eksport, fx "Referat – Projektmøde.md". Tegn, der ikke må stå i et filnavn, bliver til bindestreger.</summary>
    public static string ExportFileName(string title)
    {
        var name = new string(MeetingReportPrompts.Clean(title).Select(c => "/\\:*?\"<>|".Contains(c) || char.IsControl(c) ? '-' : c).ToArray()).Trim();
        if (name.Length > 150)
        {
            name = name[..150].TrimEnd();
        }

        return name.Length == 0 ? FileName : $"Referat – {name}.md";
    }

    public static string Build(MeetingDto meeting, MeetingReportDto report, IReadOnlyList<TaskItemDto> tasks, TimeZoneInfo zone)
    {
        var text = new StringBuilder();
        text.Append("# Referat: ").Append(Line(meeting.Title)).Append("\n\n");
        if (meeting.StartedAt is { } started)
        {
            text.Append("**Tidspunkt:** ").Append(MeetingTexts.StartedText(started, zone)).Append(" (").Append(MeetingTexts.Duration(meeting.DurationMs))
                .Append(")  \n");
        }

        if (meeting.Participants.Count > 0)
        {
            text.Append("**Deltagere:** ").Append(string.Join(", ", meeting.Participants.Select(x => Line(x.Name)))).Append("  \n");
        }

        text.Append("**Status:** ")
            .Append(report.ReviewedAt is { } reviewed
                ? $"Gennemset {Date(reviewed, zone)}."
                : $"Udkast{(report.Model is null ? string.Empty : $" lavet af {Name(report)}")}. Gennemse det, før det deles.")
            .Append("\n\n");

        text.Append("## Resumé\n\n").Append(report.Summary.Trim()).Append("\n\n");
        var keyPoints = report.Items.Where(x => x.Kind == MeetingReportItemKind.KeyPoint).ToList();
        if (keyPoints.Count > 0)
        {
            text.Append("### Hovedpunkter\n\n");
            foreach (var point in keyPoints)
            {
                text.Append("- ").Append(Line(point.Text)).Append('\n');
            }

            text.Append('\n');
        }

        text.Append("## Beslutninger\n\n");
        Items(text, report.Items.Where(x => x.Kind == MeetingReportItemKind.Decision), x => Origin(x.Origin, report) + Sources(x.SourceMs));

        text.Append("## Opgaver\n\n");
        if (tasks.Count == 0)
        {
            text.Append("Ingen.\n\n");
        }
        else
        {
            foreach (var task in tasks)
            {
                text.Append(task.IsDone ? "- [x] " : "- [ ] ").Append(Line(task.Title));
                if (task.Assignee is not null)
                {
                    text.Append(" – ").Append(Line(task.Assignee));
                }

                if (task.DueDate is { } due)
                {
                    text.Append(", frist ").Append(due.ToString("d. MMMM yyyy", Danish));
                }

                text.Append(" *(").Append(Origin(task.Origin, report)).Append(Sources(task.SourceMs)).Append(")*\n");
            }

            text.Append('\n');
        }

        text.Append("## Åbne spørgsmål\n\n");
        Items(text, report.Items.Where(x => x.Kind == MeetingReportItemKind.OpenQuestion), x => Sources(x.SourceMs).TrimStart(',', ' '));
        return text.ToString().TrimEnd() + "\n";
    }

    /// <summary>"besluttet" eller "foreslået af Mette" (assistentens navn, da referatet blev lavet).</summary>
    public static string Origin(MeetingItemOrigin origin, MeetingReportDto report) =>
        origin == MeetingItemOrigin.Decided ? "besluttet" : $"foreslået af {Name(report)}";

    private static void Items(StringBuilder text, IEnumerable<MeetingReportItemDto> items, Func<MeetingReportItemDto, string> note)
    {
        var any = false;
        foreach (var item in items)
        {
            any = true;
            text.Append("- ").Append(Line(item.Text));
            var extra = note(item);
            if (extra.Length > 0)
            {
                text.Append(" *(").Append(extra).Append(")*");
            }

            text.Append('\n');
        }

        text.Append(any ? "\n" : "Ingen.\n\n");
    }

    /// <summary>Kildesporene, fx ", 00:12:05, 00:14:30".</summary>
    private static string Sources(IReadOnlyList<long> sourceMs) =>
        sourceMs.Count == 0 ? string.Empty : ", " + string.Join(", ", sourceMs.Select(MeetingTexts.Timestamp));

    private static string Name(MeetingReportDto report) => string.IsNullOrWhiteSpace(report.AssistantName) ? "assistenten" : report.AssistantName;

    private static string Date(DateTime utc, TimeZoneInfo zone) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone).ToString("d. MMMM yyyy", Danish);

    private static string Line(string text) => MeetingReportPrompts.Clean(text);
}
