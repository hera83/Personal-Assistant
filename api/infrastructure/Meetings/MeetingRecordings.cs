using System.Collections.Concurrent;

namespace api.Infrastructure.Meetings;

/// <summary>
/// Optagelserne, der kører lige nu (singleton), én pr. møde (step 15). En optagelse lever videre, når forbindelsen falder, til
/// browseren tager den op igen med meeting_start, til den stoppes, eller til MeetingRecordingWorker stopper den efter
/// Meetings:ReconnectMinutes uden lyd. Genstartes api, er optagelserne væk, og managers/Meetings afslutter dem ved opstart.
/// </summary>
public sealed class MeetingRecordings(MeetingSegmenters segmenters) : IDisposable
{
    /// <summary>
    /// Når api lukker: filerne afsluttes, så lyden kan afspilles helt til enden. Møderne står stadig som optagende i databasen og afsluttes
    /// ved næste opstart (MeetingRecordingWorker).
    /// </summary>
    public void Dispose()
    {
        foreach (var recording in _recordings.Values)
        {
            recording.Finish();
            recording.Dispose();
        }

        _recordings.Clear();
    }

    private readonly ConcurrentDictionary<Guid, MeetingRecording> _recordings = new();

    public MeetingRecording? Find(Guid meetingId) => _recordings.GetValueOrDefault(meetingId);

    public IReadOnlyList<MeetingRecording> All => _recordings.Values.ToList();

    private readonly object _lock = new();

    /// <summary>Starter en optagelse, eller giver den, der allerede kører for mødet (fx fra en anden fane). Filen oprettes kun én gang.</summary>
    public MeetingRecording Start(Guid meetingId, Guid userId, string relativePath, string absolutePath, int bitrate, DateTime now)
    {
        lock (_lock)
        {
            if (_recordings.TryGetValue(meetingId, out var existing))
            {
                return existing;
            }

            var recording = new MeetingRecording(meetingId, userId, relativePath, new OggOpusRecorder(absolutePath, bitrate), segmenters.Create(), now);
            _recordings[meetingId] = recording;
            return recording;
        }
    }

    /// <summary>Fjerner optagelsen fra listen (efter Finish).</summary>
    public MeetingRecording? Remove(Guid meetingId) => _recordings.TryRemove(meetingId, out var recording) ? recording : null;

    private readonly HashSet<Guid> _busy = [];

    /// <summary>
    /// Eneret på at afslutte eller slette et møde: stop fra browseren, statusjobbet, opstarten og sletning kan ramme samme møde samtidig,
    /// og lyden må kun få én række. null, når en anden er i gang. Gives fri med Dispose.
    /// </summary>
    public IDisposable? TryClaim(Guid meetingId)
    {
        lock (_lock)
        {
            return _busy.Add(meetingId) ? new Claim(this, meetingId) : null;
        }
    }

    private sealed class Claim(MeetingRecordings owner, Guid meetingId) : IDisposable
    {
        private int _released;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _released, 1) == 0)
            {
                lock (owner._lock)
                {
                    owner._busy.Remove(meetingId);
                }
            }
        }
    }
}
