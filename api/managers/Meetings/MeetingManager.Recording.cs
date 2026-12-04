using System.Text;
using api.Data.Models;
using api.Extensions;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Infrastructure.Connections;
using api.Infrastructure.Meetings;
using api.Managers.Conversations;
using api.Managers.Meetings.Dtos;
using api.Repositories.DocumentFiles.Dtos;
using api.Repositories.DocumentFolders;
using api.Repositories.Meetings.Dtos;
using api.Repositories.TranscriptSegments.Dtos;

namespace api.Managers.Meetings;

/// <summary>
/// Optagelsen (step 15): browseren sender PCM16 i 16 kHz, og optagelsen (MeetingRecordings) skriver Ogg/Opus til en fil i DocumentFiles/
/// og deler lyden i ytringer, som transskriberes med rollen Tale ind og gemmes løbende (tale-spiket, step 02). Når optagelsen stopper, får
/// lyden og Transskription.md deres rækker i mødets mappe. Optagelsen lever videre, når forbindelsen falder, så browseren kan sende den
/// lyd, den har gemt imens. Genstartes api midt i en optagelse, afsluttes den ved opstart med det, der nåede at blive gemt.
/// </summary>
public partial class MeetingManager
{
    public const string RecordingExtension = ".ogg";
    /// <summary>
    /// Standarden for Meetings:RecordingBitrate (step 31). Step 30 målte med den indbyggede Parakeet, at 16 kbit/s gav 3-14 procentpoint
    /// flere ordfejl end ukomprimeret lyd og 24 kbit/s op til 3 procentpoint flere i et støjende rum, mens 48 kbit/s højst var 0,4
    /// procentpoint dårligere i det rene rum og ikke dårligere i støj eller langt fra mikrofonen. Det fylder ca. 20 MB i timen.
    /// </summary>
    public const int DefaultBitrate = 48_000;

    /// <summary>Grænserne for Meetings:RecordingBitrate. Over 64 kbit/s giver 16 kHz-lyd ingen forbedring (step 30).</summary>
    public const int MinBitrate = 8_000;
    public const int MaxBitrate = 64_000;

    public async Task<RecordingResultDto> StartRecordingAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        var meeting = await meetings.GetByIdAsync(userId, id, cancellationToken);
        if (meeting is null)
        {
            return new RecordingResultDto { Outcome = MeetingOutcome.NotFound };
        }

        if (Live(userId, id) is { } live)
        {
            return new RecordingResultDto
            {
                Outcome = MeetingOutcome.Success,
                Status = live.Paused ? MeetingStatus.Paused : MeetingStatus.Recording,
                DurationMs = live.DurationMs,
                AlreadyRecording = true
            };
        }

        if (meeting.Status != MeetingStatus.Ready)
        {
            // Stoppet, eller api blev genstartet midt i optagelsen: det, der nåede at blive gemt, er mødet. Afslutter en anden det lige
            // nu (fx stop fra en anden fane), gør den det færdigt.
            if (meeting.Status != MeetingStatus.Stopped)
            {
                using var claim = recordings.TryClaim(id);
                if (claim is not null && Live(userId, id) is null &&
                    await meetings.GetByIdAsync(userId, id, cancellationToken) is { Status: not (MeetingStatus.Stopped or MeetingStatus.Ready) } current)
                {
                    await FinalizeAsync(userId, current, current.DurationMs, cancellationToken);
                }
            }

            return new RecordingResultDto { Outcome = MeetingOutcome.Stopped, Status = MeetingStatus.Stopped, DurationMs = meeting.DurationMs };
        }

        var target = files.BeginRecording(RecordingExtension);
        var bitrate = Math.Clamp(configuration.GetValue("Meetings:RecordingBitrate", DefaultBitrate), MinBitrate, MaxBitrate);
        var recording = recordings.Start(id, userId, target.RelativePath, target.AbsolutePath, bitrate, Now);
        if (!await meetings.StartRecordingAsync(userId, id, recording.RelativePath, Now, cancellationToken))
        {
            // Mødet blev slettet i samme øjeblik: optagelsen og dens fil fjernes igen.
            recording.Finish();
            recordings.Remove(id);
            recording.Dispose();
            await files.DeleteRecordingAsync(recording.RelativePath, cancellationToken);
            return new RecordingResultDto { Outcome = MeetingOutcome.NotFound };
        }

        return new RecordingResultDto { Outcome = MeetingOutcome.Success, Status = MeetingStatus.Recording, DurationMs = recording.DurationMs };
    }

    public async Task<RecordingResultDto> PauseRecordingAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        if (Live(userId, id) is not { } live)
        {
            return await NotLiveAsync(userId, id, cancellationToken);
        }

        var pending = live.Pause(Now);
        await meetings.SetRecordingStateAsync(userId, id, MeetingStatus.Paused, live.DurationMs, cancellationToken);
        return new RecordingResultDto { Outcome = MeetingOutcome.Success, Status = MeetingStatus.Paused, DurationMs = live.DurationMs, PendingSegment = pending };
    }

    public async Task<RecordingResultDto> ResumeRecordingAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        if (Live(userId, id) is not { } live)
        {
            return await NotLiveAsync(userId, id, cancellationToken);
        }

        live.Resume(Now);
        await meetings.SetRecordingStateAsync(userId, id, MeetingStatus.Recording, live.DurationMs, cancellationToken);
        return new RecordingResultDto { Outcome = MeetingOutcome.Success, Status = MeetingStatus.Recording, DurationMs = live.DurationMs };
    }

    public async Task WarmUpAsync(CancellationToken cancellationToken = default)
    {
        // Tale ind først: den skriver mødet ned fra første ytring. Samtale indlæses først, når nogen siger navnet, så den ikke skubber
        // Tale ind ud af VRAM, hvis de er forskellige modeller (transskriptionen går forud under møder).
        foreach (var role in new[] { AiModelRoles.SpeechIn, AiModelRoles.SpeechOut })
        {
            var selection = await modelRoles.GetSelectionAsync(role, cancellationToken);
            if (selection is null || !selection.ServerIsActive)
            {
                continue;
            }

            var adapter = adapters.Get(selection.ServerType);
            var capabilities = adapter.CapabilitiesFor(selection.ServerCapabilities);
            var keepAlive = capabilities.HasFlag(AiServerCapabilities.KeepLoaded) ? selection.KeepAlive : null;
            if (!capabilities.HasFlag(AiServerCapabilities.LoadModel) || keepAlive == "0")
            {
                continue;
            }

            try
            {
                await adapter.LoadModelAsync(new AiServerConnection(selection.BaseUrl, selection.ApiKey, selection.RequestTimeoutSeconds),
                    new AiLoadModelRequestDto
                    {
                        Model = selection.ModelName,
                        ContextLength = capabilities.HasFlag(AiServerCapabilities.ContextInfo) ? selection.ContextLength : null,
                        KeepAlive = keepAlive
                    }, cancellationToken);
            }
            catch (Exception ex) when (ex is AiServerException or ConnectionSecretException)
            {
                // Et forventet udfald: optagelsen kører videre, og ytringerne transskriberes, når serveren svarer (som Test forbindelse,
                // connections.md regel 9).
                logger.LogWarning(ex, "Warm-up of the model role {Role} for a meeting failed", role);
            }
        }
    }

    public async Task<TranscribedSegmentDto> TranscribeSegmentAsync(Guid userId, Guid id, MeetingAudioSegment segment, bool findQuestion = true,
        CancellationToken cancellationToken = default)
    {
        var selection = await modelRoles.GetSelectionAsync(AiModelRoles.SpeechIn, cancellationToken);
        if (selection is null || !selection.ServerIsActive)
        {
            return new TranscribedSegmentDto { Outcome = selection is null ? MeetingTranscriptionOutcome.NoModel : MeetingTranscriptionOutcome.ServerInactive };
        }

        var adapter = adapters.Get(selection.ServerType);
        var capabilities = adapter.CapabilitiesFor(selection.ServerCapabilities);
        var model = await aiServerModels.GetByIdAsync(selection.AiServerModelId, cancellationToken);
        var pcm = segment.Pcm16.Length > MaxSegmentBytes ? segment.Pcm16[..MaxSegmentBytes] : segment.Pcm16;
        var result = await adapter.TranscribeAsync(new AiServerConnection(selection.BaseUrl, selection.ApiKey, selection.RequestTimeoutSeconds),
            new AiTranscriptionRequestDto
            {
                Model = selection.ModelName,
                Wav = PcmAudioHelper.ToWav(PcmAudioHelper.Normalize(pcm), PcmAudioHelper.SpeechInSampleRate),
                Language = AiSpeech.Language,
                Instructions = AiSpeech.DanishTranscriptionInstructions,
                ContextLength = capabilities.HasFlag(AiServerCapabilities.ContextInfo) ? selection.ContextLength : null,
                KeepAlive = capabilities.HasFlag(AiServerCapabilities.KeepLoaded) ? selection.KeepAlive : null,
                Think = model?.Capabilities.Contains(AiModelCapabilities.Thinking) == true ? false : null
            }, cancellationToken);

        // Det, deltagerne sagde, logges aldrig (logging.md regel 5).
        var text = SpeechText.CleanTranscript(result.Text);
        if (text.Length == 0)
        {
            return new TranscribedSegmentDto { Outcome = MeetingTranscriptionOutcome.Empty };
        }

        var saved = await segments.AddAsync(userId, new CreateTranscriptSegmentDto
        {
            MeetingId = id,
            StartMs = segment.StartMs,
            EndMs = segment.EndMs,
            Text = text,
            Speaker = TranscriptSpeaker.Participant
        }, cancellationToken);
        if (saved is null)
        {
            return new TranscribedSegmentDto { Outcome = MeetingTranscriptionOutcome.NotFound };
        }

        await meetings.UpdateDurationAsync(userId, id, Live(userId, id)?.DurationMs ?? segment.EndMs, cancellationToken);
        string? question = null;
        if (findQuestion)
        {
            var settings = await userSettings.GetAsync(userId, cancellationToken);
            question = MeetingWakeWord.FindQuestion(text, settings.WakeWord ?? settings.AssistantName,
                Math.Clamp(configuration.GetValue("Meetings:WakeWordMaxDistance", 0), 0, 2));
        }

        return new TranscribedSegmentDto { Outcome = MeetingTranscriptionOutcome.Ok, Segment = saved, WakeQuestion = question };
    }

    public async Task<StopRecordingResultDto> StopRecordingAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        using var claim = recordings.TryClaim(id);
        var meeting = await meetings.GetByIdAsync(userId, id, cancellationToken);
        if (meeting is null)
        {
            // Mødet blev slettet, lige da optagelsen startede: optagelsen og dens fil fjernes.
            if (claim is not null && Live(userId, id) is { } orphan)
            {
                orphan.Finish();
                recordings.Remove(id);
                orphan.Dispose();
                await files.DeleteRecordingAsync(orphan.RelativePath, cancellationToken);
            }

            return new StopRecordingResultDto { Outcome = MeetingOutcome.NotFound };
        }

        if (claim is null)
        {
            // En anden stopper mødet lige nu (statusjobbet eller en anden fane). Mødet er stoppet, når den er færdig.
            return new StopRecordingResultDto
            {
                Outcome = MeetingOutcome.Stopped,
                DurationMs = Live(userId, id)?.DurationMs ?? meeting.DurationMs,
                AudioFileId = meeting.AudioFileId,
                TranscriptFileId = meeting.TranscriptFileId
            };
        }

        var live = Live(userId, id);
        if (live is null && meeting.Status is MeetingStatus.Stopped or MeetingStatus.Ready)
        {
            return new StopRecordingResultDto
            {
                Outcome = meeting.Status == MeetingStatus.Stopped ? MeetingOutcome.Stopped : MeetingOutcome.NotFound,
                DurationMs = meeting.DurationMs,
                AudioFileId = meeting.AudioFileId,
                TranscriptFileId = meeting.TranscriptFileId
            };
        }

        var durationMs = meeting.DurationMs;
        if (live is not null)
        {
            var last = live.Finish();
            durationMs = live.DurationMs;
            recordings.Remove(id);
            live.Dispose();
            if (last is not null)
            {
                await TranscribeLastAsync(userId, id, last, cancellationToken);
            }
        }

        return await FinalizeAsync(userId, (await meetings.GetByIdAsync(userId, id, cancellationToken))!, durationMs, cancellationToken);
    }

    public async Task<int> RecoverInterruptedAsync(CancellationToken cancellationToken = default)
    {
        var count = 0;
        foreach (var interrupted in await meetings.GetInterruptedAsync(cancellationToken))
        {
            using var claim = recordings.TryClaim(interrupted.Id);
            if (claim is null || recordings.Find(interrupted.Id) is not null ||
                await meetings.GetByIdAsync(interrupted.UserId, interrupted.Id, cancellationToken) is not { Status: MeetingStatus.Recording or MeetingStatus.Paused } meeting)
            {
                continue;
            }

            await FinalizeAsync(interrupted.UserId, meeting, meeting.DurationMs, cancellationToken);
            logger.LogWarning("Meeting {MeetingId} was still recording when api stopped. The recording was completed with what was saved", interrupted.Id);
            count++;
        }

        return count;
    }

    public async Task<int> StopIdleRecordingsAsync(DateTime idleBefore, CancellationToken cancellationToken = default)
    {
        var count = 0;
        foreach (var recording in recordings.All.Where(x => x.Connections == 0 && x.LastActivityAt < idleBefore))
        {
            await StopRecordingAsync(recording.UserId, recording.MeetingId, cancellationToken);
            logger.LogInformation("Meeting {MeetingId} was stopped because no connection came back", recording.MeetingId);
            count++;
        }

        return count;
    }

    public async Task<int> SaveLiveDurationsAsync(CancellationToken cancellationToken = default)
    {
        var count = 0;
        foreach (var recording in recordings.All)
        {
            if (await meetings.UpdateDurationAsync(recording.UserId, recording.MeetingId, recording.DurationMs, cancellationToken))
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Tale ind tager ca. 60 s ad gangen (spiket). Segmenteren skærer efter 30 s, så det er en sikkerhedsgrænse.</summary>
    private const int MaxSegmentBytes = ConversationManager.MaxUtteranceMs / 1000 * PcmAudioHelper.SpeechInSampleRate * 2;

    /// <summary>
    /// Den sidste ytring, når optagelsen stopper. Svarer serveren til Tale ind ikke, stopper optagelsen alligevel, og lyden ligger i
    /// filen. Bevidst undtagelse fra services.md regel 14 (api/.claude/CLAUDE.md): en fejl her må ikke koste mødets lyd.
    /// </summary>
    private async Task TranscribeLastAsync(Guid userId, Guid id, MeetingAudioSegment last, CancellationToken cancellationToken)
    {
        try
        {
            await TranscribeSegmentAsync(userId, id, last, findQuestion: false, cancellationToken);
        }
        catch (AiServerException ex)
        {
            logger.LogWarning(ex, "The last utterance in meeting {MeetingId} could not be transcribed", id);
        }
    }

    /// <summary>Lyden og Transskription.md i mødets mappe, og mødet er færdigt.</summary>
    private async Task<StopRecordingResultDto> FinalizeAsync(Guid userId, MeetingDto meeting, long durationMs, CancellationToken cancellationToken)
    {
        var (folderId, newFolder) = await FolderForFilesAsync(userId, meeting, cancellationToken);
        var taken = folderId is null ? [] : (await files.GetInFolderAsync(userId, folderId.Value, cancellationToken)).Select(x => x.Name).ToList();

        Guid? audioId = null;
        if (meeting.RecordingPath is { } recordingPath && folderId is not null)
        {
            var name = DocumentPath.UniqueName(MeetingTexts.AudioFileName, taken, isFile: true);
            var audio = await files.CompleteRecordingAsync(userId, new CompleteDocumentRecordingDto
            {
                FolderId = folderId.Value,
                Name = name,
                ContentType = MeetingTexts.AudioContentType,
                RelativePath = recordingPath,
                Source = DocumentSource.Meeting
            }, cancellationToken);
            audioId = audio?.Id;
            taken.Add(name);
        }

        Guid? transcriptId = null;
        if (folderId is not null)
        {
            var settings = await userSettings.GetAsync(userId, cancellationToken);
            meeting.DurationMs = durationMs;
            var markdown = MeetingTexts.TranscriptMarkdown(meeting, await segments.GetForMeetingAsync(userId, meeting.Id, cancellationToken),
                settings.AssistantName, time.LocalTimeZone);
            var name = DocumentPath.UniqueName(MeetingTexts.TranscriptFileName, taken, isFile: true);
            await using var content = new MemoryStream(Encoding.UTF8.GetBytes(markdown));
            var transcript = await files.CreateAsync(userId, new CreateDocumentFileDto
            {
                FolderId = folderId.Value,
                Name = name,
                OriginalFileName = name,
                ContentType = DocumentFileHelper.MarkdownContentType,
                Extension = DocumentFileHelper.MarkdownExtension,
                Source = DocumentSource.Meeting,
                Content = content
            }, cancellationToken);
            transcriptId = transcript.Id;
        }

        await meetings.CompleteRecordingAsync(userId, meeting.Id, new CompleteMeetingRecordingDto
        {
            EndedAt = Now,
            DurationMs = durationMs,
            AudioFileId = audioId,
            TranscriptFileId = transcriptId,
            FolderId = newFolder ? folderId : null
        }, cancellationToken);
        return new StopRecordingResultDto { Outcome = MeetingOutcome.Success, DurationMs = durationMs, AudioFileId = audioId, TranscriptFileId = transcriptId };
    }

    /// <summary>Mødets mappe, eller en ny, når den er slettet eller ligger i papirkurven.</summary>
    private async Task<(Guid? FolderId, bool New)> FolderForFilesAsync(Guid userId, MeetingDto meeting, CancellationToken cancellationToken)
    {
        if (meeting.FolderId is { } folderId && await folders.GetByIdAsync(userId, folderId, cancellationToken) is { DeletedAt: null })
        {
            return (folderId, false);
        }

        return (await CreateFolderAsync(userId, meeting.Title, cancellationToken), true);
    }

    private async Task<RecordingResultDto> NotLiveAsync(Guid userId, Guid id, CancellationToken cancellationToken)
    {
        var meeting = await meetings.GetByIdAsync(userId, id, cancellationToken);
        return meeting is null
            ? new RecordingResultDto { Outcome = MeetingOutcome.NotFound }
            : new RecordingResultDto { Outcome = MeetingOutcome.Stopped, Status = meeting.Status, DurationMs = meeting.DurationMs };
    }
}
