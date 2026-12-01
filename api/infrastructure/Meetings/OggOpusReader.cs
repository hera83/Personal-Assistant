using Concentus;
using Concentus.Oggfile;

namespace api.Infrastructure.Meetings;

/// <summary>
/// Læser en mødeoptagelse (Ogg/Opus fra OggOpusRecorder) som PCM16 mono i 16 kHz, en pakke ad gangen, så en optagelse på 90 minutter
/// aldrig ligger i hukommelsen på én gang (Transskribér igen, step 16).
/// </summary>
public static class OggOpusReader
{
    public static IEnumerable<byte[]> ReadPcm16(string path, CancellationToken cancellationToken = default)
    {
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        var decoder = OpusCodecFactory.CreateDecoder(MeetingSegmenter.SampleRate, 1);
        var ogg = new OpusOggReadStream(decoder, file);
        while (ogg.HasNextPacket)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var samples = ogg.DecodeNextPacket();
            if (samples is null || samples.Length == 0)
            {
                continue;
            }

            var bytes = new byte[samples.Length * 2];
            Buffer.BlockCopy(samples, 0, bytes, 0, bytes.Length);
            yield return bytes;
        }
    }
}
