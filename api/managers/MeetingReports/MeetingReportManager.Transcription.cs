using api.Data.Models;
using api.Extensions;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Infrastructure.Meetings;
using api.Managers.Conversations;
using api.Managers.Meetings;
using api.Repositories.DocumentFiles.Dtos;
using api.Repositories.TranscriptSegments.Dtos;

namespace api.Managers.MeetingReports;

/// <summary>
/// Transskribér igen (step 16): mødets lyd læses fra Optagelse.ogg, deles i ytringer som under mødet (MeetingSegmenters, step 33) og skrives ned med
/// rollen Transskription, en mere præcis model end Tale ind. Deltagernes afsnit erstattes, når hele lyden er skrevet ned, og assistentens svar
/// bliver. Transskription.md får en ny version. Referatet laves ikke igen af sig selv, medmindre det venter på transskriptionen.
/// </summary>
public partial class MeetingReportManager
{
    /// <summary>En ytring er højst 30 s (MeetingSegmenter), og mere sendes aldrig til modellen.</summary>
    private const int MaxSegmentBytes = 30 * MeetingSegmenter.SampleRate * 2;

    private async Task RetranscribeMeetingAsync(Guid userId, Guid meetingId, CancellationToken cancellationToken)
    {
        var meeting = await meetings.GetByIdAsync(userId, meetingId, cancellationToken);
        if (meeting is null)
        {
            return;
        }

        var selection = await modelRoles.GetSelectionAsync(AiModelRoles.Transcription, cancellationToken);
        if (selection is not { ServerIsActive: true })
        {
            throw new WorkFailedException(selection is null
                ? "Rollen Transskription har ingen model. En administrator kan vælge en under Indstillinger → Modelroller."
                : "Serveren til Transskription er slået fra.");
        }

        var audio = meeting.AudioFileId is { } audioId ? await files.GetContentAsync(userId, audioId, cancellationToken) : null;
        if (audio is null || !File.Exists(audio.AbsolutePath))
        {
            throw new WorkFailedException("Mødet har ingen lyd at transskribere (den kan ligge i papirkurven).");
        }

        await meetings.SetRetranscriptionAsync(userId, meetingId, RetranscriptionStatus.Running, null, null, cancellationToken);
        var adapter = adapters.Get(selection.ServerType);
        var capabilities = adapter.CapabilitiesFor(selection.ServerCapabilities);
        var model = await aiServerModels.GetByIdAsync(selection.AiServerModelId, cancellationToken);
        var connection = new AiServerConnection(selection.BaseUrl, selection.ApiKey, selection.RequestTimeoutSeconds);
        using var segmenter = segmenters.Create();
        var transcribed = new List<CreateTranscriptSegmentDto>();

        async Task TranscribeAsync(MeetingAudioSegment segment)
        {
            var pcm = segment.Pcm16.Length > MaxSegmentBytes ? segment.Pcm16[..MaxSegmentBytes] : segment.Pcm16;
            var result = await adapter.TranscribeAsync(connection, new AiTranscriptionRequestDto
            {
                Model = selection.ModelName,
                Wav = PcmAudioHelper.ToWav(PcmAudioHelper.Normalize(pcm), PcmAudioHelper.SpeechInSampleRate),
                Language = AiSpeech.Language,
                Instructions = AiSpeech.DanishTranscriptionInstructions,
                ContextLength = capabilities.HasFlag(AiServerCapabilities.ContextInfo) ? selection.ContextLength : null,
                KeepAlive = capabilities.HasFlag(AiServerCapabilities.KeepLoaded) ? selection.KeepAlive : null,
                Think = model?.Capabilities.Contains(AiModelCapabilities.Thinking) == true ? false : null
            }, cancellationToken);
            var text = SpeechText.CleanTranscript(result.Text);
            if (text.Length > 0)
            {
                transcribed.Add(new CreateTranscriptSegmentDto
                {
                    MeetingId = meetingId,
                    StartMs = segment.StartMs,
                    EndMs = segment.EndMs,
                    // Repositoriet afkorter teksten til kolonnen, som under mødet.
                    Text = text,
                    Speaker = TranscriptSpeaker.Participant
                });
            }
        }

        foreach (var pcm in OggOpusReader.ReadPcm16(audio.AbsolutePath, cancellationToken))
        {
            foreach (var segment in segmenter.Add(pcm))
            {
                await TranscribeAsync(segment);
            }
        }

        if (segmenter.Flush() is { } last)
        {
            await TranscribeAsync(last);
        }

        // Ingen tekst (en model, der ikke kan høre lyden, eller en lydfil uden lyd) må ikke slette transskriptionen fra mødet.
        if (transcribed.Count == 0 &&
            (await segments.GetForMeetingAsync(userId, meetingId, cancellationToken)).Any(x => x.Speaker == TranscriptSpeaker.Participant))
        {
            throw new WorkFailedException(
                "Transskribér igen gav ingen tekst, så transskriptionen fra mødet er beholdt. Prøv igen, eller vælg en anden model til rollen Transskription.");
        }

        await segments.ReplaceParticipantSegmentsAsync(userId, meetingId, transcribed, cancellationToken);
        await UpdateTranscriptFileAsync(userId, meetingId, cancellationToken);
        await meetings.SetRetranscriptionAsync(userId, meetingId, RetranscriptionStatus.Done, null, Now, cancellationToken);
        logger.LogInformation("Meeting {MeetingId} transcribed again with {Model}: {Segments} segments", meetingId, selection.ModelName, transcribed.Count);
    }

    /// <summary>Transskription.md i mødets mappe får en ny version med den nye transskription. Er filen væk, sker der intet.</summary>
    private async Task UpdateTranscriptFileAsync(Guid userId, Guid meetingId, CancellationToken cancellationToken)
    {
        var meeting = await meetings.GetByIdAsync(userId, meetingId, cancellationToken);
        if (meeting?.TranscriptFileId is not { } fileId || await files.GetByIdAsync(userId, fileId, cancellationToken) is null)
        {
            return;
        }

        var settings = await userSettings.GetAsync(userId, cancellationToken);
        var markdown = MeetingTexts.TranscriptMarkdown(meeting, await segments.GetForMeetingAsync(userId, meetingId, cancellationToken),
            settings.AssistantName, time.LocalTimeZone);
        await using var content = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(markdown));
        await files.UpdateContentAsync(userId, fileId, new UpdateDocumentFileContentDto
        {
            ContentType = MeetingReportMarkdown.ContentType,
            Extension = ".md",
            ContentSource = DocumentSource.Meeting,
            Content = content
        }, cancellationToken);
    }
}
