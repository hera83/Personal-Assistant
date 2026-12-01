using System.Text;
using api.Data.Models;
using api.Managers.Documents;
using api.Managers.MeetingReports.Dtos;
using api.Managers.Meetings;
using api.Managers.Memories;
using api.Repositories.Deliverables.Dtos;
using api.Repositories.DocumentFiles.Dtos;
using api.Repositories.DocumentFolders;
using api.Repositories.DocumentFolders.Dtos;

namespace api.Managers.MeetingReports;

/// <summary>
/// Leverancer (step 16): en projektplan eller en POC-specifikation ud fra et møde eller en samtale. Bestillingen gemmes med det samme (mapper
/// i stien, der mangler, oprettes), og baggrundsjobbet skriver dokumentet med rollen Dokumentproduktion og gemmer det som Markdown i
/// mappen. Et dokument fra et møde er lavet ud fra det, deltagerne sagde, så det er indhold udefra (tools.md regel 11).
/// </summary>
public partial class MeetingReportManager
{
    public async Task<DeliverableResultDto> CreateDeliverableAsync(Guid userId, NewDeliverableDto dto, CancellationToken cancellationToken = default)
    {
        if ((dto.MeetingId is null) == (dto.ConversationId is null))
        {
            return DeliverableResultDto.Fail(DeliverableOutcome.Invalid, "Vælg enten et møde eller en samtale.");
        }

        var instructions = MeetingReportPrompts.Clean(dto.Instructions);
        if (instructions.Length > DeliverablePrompts.MaxInstructionsLength)
        {
            return DeliverableResultDto.Fail(DeliverableOutcome.Invalid, $"Ønskerne må højst være {DeliverablePrompts.MaxInstructionsLength} tegn.");
        }

        string subject;
        Guid? meetingFolderId = null;
        Guid? projectId;
        if (dto.MeetingId is { } meetingId)
        {
            var meeting = await meetings.GetByIdAsync(userId, meetingId, cancellationToken);
            if (meeting is null)
            {
                return DeliverableResultDto.Fail(DeliverableOutcome.NotFound, "Mødet findes ikke.");
            }

            if (meeting.Status != MeetingStatus.Stopped)
            {
                return DeliverableResultDto.Fail(DeliverableOutcome.NotStopped, "Leverancer kan laves, når optagelsen er stoppet.");
            }

            subject = meeting.Title;
            meetingFolderId = meeting.FolderId;
            projectId = meeting.ProjectId;
        }
        else
        {
            var conversation = await conversations.GetByIdAsync(userId, dto.ConversationId!.Value, cancellationToken);
            if (conversation is null)
            {
                return DeliverableResultDto.Fail(DeliverableOutcome.NotFound, "Samtalen findes ikke.");
            }

            subject = conversation.Title;
            projectId = conversation.ProjectId;
        }

        // En leverance fra et projekts møde eller samtale gemmes som standard i projektets mappe (step 18).
        var projectFolderId = projectId is { } project ? (await projects.GetByIdAsync(userId, project, cancellationToken))?.FolderId : null;
        var (folder, error) = await TargetFolderAsync(userId, dto, projectFolderId, meetingFolderId, cancellationToken);
        if (folder is null)
        {
            return DeliverableResultDto.Fail(DeliverableOutcome.InvalidFolder, error ?? "Mappen findes ikke.");
        }

        var fileName = DeliverablePrompts.FileName(dto.Kind, subject);
        var created = await deliverables.CreateAsync(userId, new CreateDeliverableDto
        {
            Kind = dto.Kind,
            MeetingId = dto.MeetingId,
            ConversationId = dto.ConversationId,
            FolderId = folder.Id,
            FileName = fileName,
            Instructions = instructions.Length == 0 ? null : instructions
        }, cancellationToken);
        var paths = await folders.GetPathsAsync(userId, [folder.Id], cancellationToken);
        return new DeliverableResultDto
        {
            Outcome = DeliverableOutcome.Success,
            Deliverable = created,
            Path = DocumentPath.Combine(paths.GetValueOrDefault(folder.Id) ?? folder.Name, fileName)
        };
    }

    public Task<List<DeliverableDto>> GetDeliverablesAsync(Guid userId, Guid? meetingId, CancellationToken cancellationToken = default) =>
        deliverables.GetAllAsync(userId, meetingId, cancellationToken);

    public Task<DeliverableDto?> GetDeliverableAsync(Guid userId, Guid id, CancellationToken cancellationToken = default) =>
        deliverables.GetByIdAsync(userId, id, cancellationToken);

    public async Task<DeliverableResultDto> RetryDeliverableAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        var deliverable = await deliverables.GetByIdAsync(userId, id, cancellationToken);
        if (deliverable is null)
        {
            return DeliverableResultDto.Fail(DeliverableOutcome.NotFound, "Leverancen findes ikke.");
        }

        if (deliverable.Status != DeliverableStatus.Failed)
        {
            return DeliverableResultDto.Fail(DeliverableOutcome.NotFailed, "Kun en leverance, der er fejlet, kan prøves igen.");
        }

        await deliverables.SetStatusAsync(userId, id, DeliverableStatus.Queued, null, cancellationToken);
        return new DeliverableResultDto { Outcome = DeliverableOutcome.Success, Deliverable = await deliverables.GetByIdAsync(userId, id, cancellationToken) };
    }

    private async Task GenerateDeliverableAsync(Guid userId, Guid id, CancellationToken cancellationToken)
    {
        var deliverable = await deliverables.GetByIdAsync(userId, id, cancellationToken);
        if (deliverable is not { Status: DeliverableStatus.Queued })
        {
            return;
        }

        var selection = await DocumentsSelectionAsync(cancellationToken);
        await deliverables.SetStatusAsync(userId, id, DeliverableStatus.Generating, null, cancellationToken);
        var budget = DeliverablePrompts.SourceBudgetChars(selection.ContextLength);
        var (subject, source, described, fromMeeting) = deliverable.MeetingId is { } meetingId
            ? await MeetingSourceAsync(userId, meetingId, budget, cancellationToken)
            : await ConversationSourceAsync(userId, deliverable.ConversationId, budget, cancellationToken);

        var messages = DeliverablePrompts.BuildMessages(deliverable.Kind, subject, source, deliverable.Instructions);
        var answer = await AskAsync(selection, messages, DeliverablePrompts.MaxTokens, cancellationToken);
        var document = DeliverablePrompts.ParseDocument(answer, deliverable.Kind, subject) ??
                       DeliverablePrompts.ParseDocument(await AskAsync(selection, MeetingReportPrompts.WithRetry(messages, answer, DeliverablePrompts.RetryMessage),
                           DeliverablePrompts.MaxTokens, cancellationToken), deliverable.Kind, subject)
                       ?? throw new WorkFailedException("Modellen svarede ikke med et dokument. Prøv igen.");

        var settings = await userSettings.GetAsync(userId, cancellationToken);
        var folder = deliverable.FolderId is { } folderId ? await folders.GetByIdAsync(userId, folderId, cancellationToken) : null;
        folder ??= (await folders.EnsureRootsAsync(userId, cancellationToken)).First(x => x.Root == DocumentRoot.Hotel);
        var taken = (await files.GetInFolderAsync(userId, folder.Id, cancellationToken)).Select(x => x.Name)
            .Concat((await folders.GetChildrenAsync(userId, folder.Id, cancellationToken)).Select(x => x.Name));
        var name = DocumentPath.UniqueName(deliverable.FileName, taken, isFile: true);
        await using var content = new MemoryStream(Encoding.UTF8.GetBytes(document + DeliverablePrompts.Footer(settings.AssistantName, described)));
        var created = await files.CreateAsync(userId, new CreateDocumentFileDto
        {
            FolderId = folder.Id,
            Name = name,
            OriginalFileName = name,
            ContentType = MeetingReportMarkdown.ContentType,
            Extension = ".md",
            Source = fromMeeting ? DocumentSource.Meeting : DocumentSource.Assistant,
            Content = content
        }, cancellationToken);
        await deliverables.CompleteAsync(userId, id, created.Id, created.Name, selection.ModelName, Now, cancellationToken);
        logger.LogInformation("Deliverable {DeliverableId} ({Kind}) saved as file {FileId}", id, deliverable.Kind, created.Id);
    }

    /// <summary>Mødet som kilde: referatet, når det er færdigt, og så meget af transskriptionen, der er plads til.</summary>
    private async Task<(string Subject, string Source, string Described, bool FromMeeting)> MeetingSourceAsync(Guid userId, Guid meetingId, int budget,
        CancellationToken cancellationToken)
    {
        var meeting = await meetings.GetByIdAsync(userId, meetingId, cancellationToken) ??
                      throw new WorkFailedException("Mødet findes ikke længere.");
        var zone = time.LocalTimeZone;
        var text = new StringBuilder();
        var report = await reports.GetByMeetingAsync(userId, meetingId, cancellationToken);
        if (report?.Status == MeetingReportStatus.Ready)
        {
            text.Append(MeetingReportMarkdown.Build(meeting, report, await taskItems.GetForMeetingAsync(userId, meetingId, cancellationToken), zone)).Append('\n');
        }
        else
        {
            text.Append("Mødet: ").Append(meeting.Title).Append('\n');
            text.Append("Deltagere: ").Append(string.Join(", ", meeting.Participants.Select(x => x.Name))).Append("\n\n");
        }

        var settings = await userSettings.GetAsync(userId, cancellationToken);
        var lines = MeetingTexts.TranscriptLines(await segments.GetForMeetingAsync(userId, meetingId, cancellationToken), settings.AssistantName)
            .Split('\n', StringSplitOptions.RemoveEmptyEntries);
        text.Append("## Transskription\n\n");
        foreach (var line in lines)
        {
            if (text.Length + line.Length + 1 > budget)
            {
                text.Append("(Resten af transskriptionen er udeladt.)\n");
                break;
            }

            text.Append(line).Append('\n');
        }

        var date = meeting.StartedAt is { } started ? " " + MeetingTexts.StartedText(started, zone) : string.Empty;
        return (meeting.Title, text.ToString(), $"mødet »{meeting.Title}«{date}", true);
    }

    /// <summary>Samtalen som kilde: de nyeste beskeder, der er plads til.</summary>
    private async Task<(string Subject, string Source, string Described, bool FromMeeting)> ConversationSourceAsync(Guid userId, Guid? conversationId,
        int budget, CancellationToken cancellationToken)
    {
        var conversation = conversationId is { } id ? await conversations.GetByIdAsync(userId, id, cancellationToken) : null;
        if (conversation is null)
        {
            throw new WorkFailedException("Samtalen findes ikke længere.");
        }

        var messages = (await conversations.GetMessagesAsync(userId, conversation.Id, cancellationToken))
            .Where(x => x.Status != ConversationMessageStatus.Streaming).ToList();
        return (conversation.Title, MemoryPrompts.BuildTranscript(messages, budget), $"samtalen »{conversation.Title}«", false);
    }

    /// <summary>
    /// Mappen til leverancen: den valgte (id eller sti, mapper, der mangler, oprettes), ellers projektets mappe (step 18), ellers mødets
    /// mappe, ellers Dokumenthotel.
    /// </summary>
    private async Task<(DocumentFolderDto? Folder, string? Error)> TargetFolderAsync(Guid userId, NewDeliverableDto dto, Guid? projectFolderId,
        Guid? meetingFolderId, CancellationToken cancellationToken)
    {
        if (dto.FolderId is { } folderId)
        {
            return (await folders.GetByIdAsync(userId, folderId, cancellationToken), "Mappen findes ikke.");
        }

        if (!string.IsNullOrWhiteSpace(dto.FolderPath))
        {
            return await EnsureFolderPathAsync(userId, dto.FolderPath, cancellationToken);
        }

        if (projectFolderId is { } projectFolder && await folders.GetByIdAsync(userId, projectFolder, cancellationToken) is { } inProject)
        {
            return (inProject, null);
        }

        if (meetingFolderId is { } meetingFolder && await folders.GetByIdAsync(userId, meetingFolder, cancellationToken) is { } folder)
        {
            return (folder, null);
        }

        return ((await folders.EnsureRootsAsync(userId, cancellationToken)).First(x => x.Root == DocumentRoot.Hotel), null);
    }

    /// <summary>Finder mapperne i stien og opretter dem, der mangler (som filværktøjerne, step 14).</summary>
    private async Task<(DocumentFolderDto? Folder, string? Error)> EnsureFolderPathAsync(Guid userId, string path, CancellationToken cancellationToken)
    {
        var names = DocumentPath.Split(path);
        if (names.Count == 0 || !DocumentRoots.TryParse(names[0], out var root))
        {
            return (null, "Stien skal starte med Dokumenthotel, Møder eller Projekter.");
        }

        var current = (await folders.EnsureRootsAsync(userId, cancellationToken)).First(x => x.Root == root);
        foreach (var name in names.Skip(1))
        {
            var existing = (await folders.GetChildrenAsync(userId, current.Id, cancellationToken))
                .FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
            if (existing is not null)
            {
                current = existing;
                continue;
            }

            if (DocumentNames.Validate(name, isFile: false) is { } error)
            {
                return (null, error);
            }

            if ((await files.GetInFolderAsync(userId, current.Id, cancellationToken)).Any(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                return (null, $"Der findes allerede en fil, der hedder {name}.");
            }

            var created = await folders.CreateAsync(userId, current.Id, name.Trim(), cancellationToken);
            if (created is null)
            {
                return (null, "Mappen findes ikke.");
            }

            current = created;
        }

        return (current, null);
    }
}
