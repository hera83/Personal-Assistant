using Concentus;
using Concentus.Enums;
using Concentus.Oggfile;

namespace api.Infrastructure.Meetings;

/// <summary>
/// Skriver mødets lyd som Ogg/Opus med Concentus (ren .NET), mens der optages (tale-spiket, step 02: 16-24 kbit/s fylder 6,7-9,8 MB
/// pr. time mod 115 MB som WAV. Step 30 valgte 48 kbit/s, ca. 20 MB i timen, fordi 16-24 kbit/s gav flere ordfejl i støj). Filen skrives løbende og tømmes til disken mindst hvert 5. sekund, så et nedbrud kun koster de sidste
/// sekunder. Ikke trådsikker: MeetingRecording skriver under en lås.
/// </summary>
public sealed class OggOpusRecorder : IDisposable
{
    public const int SampleRate = 16000;
    private static readonly TimeSpan FlushInterval = TimeSpan.FromSeconds(5);

    private readonly FileStream _file;
    private readonly OpusOggWriteStream _ogg;
    private short[] _samples = new short[SampleRate / 50];
    private DateTime _lastFlush = DateTime.UtcNow;
    private bool _finished;

    public OggOpusRecorder(string path, int bitrate)
    {
        _file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        var encoder = OpusCodecFactory.CreateEncoder(SampleRate, 1, OpusApplication.OPUS_APPLICATION_VOIP);
        encoder.Bitrate = bitrate;
        _ogg = new OpusOggWriteStream(encoder, _file, null, SampleRate);
    }

    /// <summary>PCM16 mono i 16 kHz (little-endian). Et ulige antal bytes skæres af.</summary>
    public void Write(ReadOnlySpan<byte> pcm16)
    {
        if (_finished)
        {
            return;
        }

        var count = pcm16.Length / 2;
        if (_samples.Length < count)
        {
            _samples = new short[count];
        }

        for (var i = 0; i < count; i++)
        {
            _samples[i] = (short)(pcm16[2 * i] | (pcm16[2 * i + 1] << 8));
        }

        _ogg.WriteSamples(_samples, 0, count);
        if (DateTime.UtcNow - _lastFlush >= FlushInterval)
        {
            _file.Flush(flushToDisk: false);
            _lastFlush = DateTime.UtcNow;
        }
    }

    /// <summary>Afslutter strømmen (sidste side) og lukker filen.</summary>
    public void Finish()
    {
        if (_finished)
        {
            return;
        }

        _finished = true;
        _ogg.Finish();
        _file.Dispose();
    }

    public void Dispose()
    {
        try
        {
            Finish();
        }
        catch (ObjectDisposedException)
        {
            // Filen er allerede lukket.
        }
    }
}
