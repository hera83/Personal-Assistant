using System.Buffers.Binary;

namespace api.Extensions;

/// <summary>
/// Lyd som PCM16 mono (little-endian), som tale ind og tale ud bruger: fra float-samples, til WAV og lineær omsampling.
/// Tale ind sendes som WAV i 16 kHz (tale-spiket, step 02), og Piper giver lyden i stemmens egen samplerate (fx 22050 Hz).
/// </summary>
public static class PcmAudioHelper
{
    /// <summary>Sampleraten for tale ind: browseren sender PCM16 i 16 kHz, og Ollama tager WAV i 16 kHz.</summary>
    public const int SpeechInSampleRate = 16000;

    /// <summary>Samples i [-1, 1] som PCM16. Værdier uden for intervallet klippes.</summary>
    public static byte[] ToPcm16(ReadOnlySpan<float> samples)
    {
        var pcm = new byte[samples.Length * 2];
        for (var i = 0; i < samples.Length; i++)
        {
            var value = (short)Math.Clamp(MathF.Round(samples[i] * 32767f), short.MinValue, short.MaxValue);
            BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(i * 2), value);
        }

        return pcm;
    }

    /// <summary>PCM16 mono som en WAV-fil (RIFF med et fmt- og et data-afsnit).</summary>
    public static byte[] ToWav(ReadOnlySpan<byte> pcm16, int sampleRate)
    {
        var length = pcm16.Length - pcm16.Length % 2;
        var wav = new byte[44 + length];
        var span = wav.AsSpan();
        "RIFF"u8.CopyTo(span);
        BinaryPrimitives.WriteInt32LittleEndian(span[4..], 36 + length);
        "WAVE"u8.CopyTo(span[8..]);
        "fmt "u8.CopyTo(span[12..]);
        BinaryPrimitives.WriteInt32LittleEndian(span[16..], 16);
        BinaryPrimitives.WriteInt16LittleEndian(span[20..], 1); // PCM
        BinaryPrimitives.WriteInt16LittleEndian(span[22..], 1); // mono
        BinaryPrimitives.WriteInt32LittleEndian(span[24..], sampleRate);
        BinaryPrimitives.WriteInt32LittleEndian(span[28..], sampleRate * 2);
        BinaryPrimitives.WriteInt16LittleEndian(span[32..], 2);
        BinaryPrimitives.WriteInt16LittleEndian(span[34..], 16);
        "data"u8.CopyTo(span[36..]);
        BinaryPrimitives.WriteInt32LittleEndian(span[40..], length);
        pcm16[..length].CopyTo(span[44..]);
        return wav;
    }

    /// <summary>Lineær omsampling af PCM16 mono. Godt nok til tale, fx fra Pipers 22050 Hz til 16 kHz.</summary>
    public static byte[] Resample(ReadOnlySpan<byte> pcm16, int fromRate, int toRate)
    {
        if (fromRate <= 0 || toRate <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(fromRate), "Sampleraten skal være positiv.");
        }

        var count = pcm16.Length / 2;
        if (fromRate == toRate || count == 0)
        {
            return pcm16[..(count * 2)].ToArray();
        }

        var outCount = (int)((long)count * toRate / fromRate);
        var result = new byte[outCount * 2];
        var ratio = (double)fromRate / toRate;
        for (var i = 0; i < outCount; i++)
        {
            var position = i * ratio;
            var index = (int)position;
            var fraction = position - index;
            var a = BinaryPrimitives.ReadInt16LittleEndian(pcm16[(index * 2)..]);
            var b = index + 1 < count ? BinaryPrimitives.ReadInt16LittleEndian(pcm16[((index + 1) * 2)..]) : a;
            var value = (short)Math.Clamp(Math.Round(a + (b - a) * fraction), short.MinValue, short.MaxValue);
            BinaryPrimitives.WriteInt16LittleEndian(result.AsSpan(i * 2), value);
        }

        return result;
    }

    /// <summary>
    /// Jævner lydstyrken ud i PCM16 mono: det højeste punkt løftes til <paramref name="targetPeakDbfs"/>, dog højst
    /// <paramref name="maxGainDb"/>. Lyd, der allerede er så høj, og stilhed gives uændret tilbage. Tale ind får derved samme
    /// lydstyrke, uanset mikrofonen, fordi browseren ikke skruer op for lyden (web/wwwroot/js/voice.js).
    /// </summary>
    public static byte[] Normalize(ReadOnlySpan<byte> pcm16, double targetPeakDbfs = -3, double maxGainDb = 24)
    {
        var count = pcm16.Length / 2;
        var peak = 0;
        for (var i = 0; i < count; i++)
        {
            peak = Math.Max(peak, Math.Abs((int)BinaryPrimitives.ReadInt16LittleEndian(pcm16[(i * 2)..])));
        }

        var gain = peak == 0 ? 1 : Math.Min(Math.Pow(10, maxGainDb / 20), Math.Pow(10, targetPeakDbfs / 20) * short.MaxValue / peak);
        if (gain <= 1)
        {
            return pcm16[..(count * 2)].ToArray();
        }

        var result = new byte[count * 2];
        for (var i = 0; i < count; i++)
        {
            var value = BinaryPrimitives.ReadInt16LittleEndian(pcm16[(i * 2)..]);
            BinaryPrimitives.WriteInt16LittleEndian(result.AsSpan(i * 2), (short)Math.Clamp(Math.Round(value * gain), short.MinValue, short.MaxValue));
        }

        return result;
    }

    /// <summary>
    /// PCM16 mono og samplerate fra en WAV-fil (RIFF): den modsatte vej af <see cref="ToWav"/>. Kun PCM16 mono understøttes.
    /// Kaster InvalidDataException for noget andet, så en fejlagtig fil bliver en fejl og ikke stilhed.
    /// </summary>
    public static (byte[] Pcm16, int SampleRate) ReadWav(ReadOnlySpan<byte> wav)
    {
        if (wav.Length < 12 || !wav[..4].SequenceEqual("RIFF"u8) || !wav[8..12].SequenceEqual("WAVE"u8))
        {
            throw new InvalidDataException("Lyden er ikke en WAV-fil.");
        }

        int? sampleRate = null;
        var position = 12;
        while (position + 8 <= wav.Length)
        {
            var size = BinaryPrimitives.ReadInt32LittleEndian(wav[(position + 4)..]);
            var body = position + 8;
            if (wav[position..(position + 4)].SequenceEqual("fmt "u8) && size >= 16 && body + 16 <= wav.Length)
            {
                var format = BinaryPrimitives.ReadInt16LittleEndian(wav[body..]);
                var channels = BinaryPrimitives.ReadInt16LittleEndian(wav[(body + 2)..]);
                var bits = BinaryPrimitives.ReadInt16LittleEndian(wav[(body + 14)..]);
                if (format != 1 || channels != 1 || bits != 16)
                {
                    throw new InvalidDataException("Lyden skal være PCM16 mono.");
                }

                sampleRate = BinaryPrimitives.ReadInt32LittleEndian(wav[(body + 4)..]);
            }
            else if (wav[position..(position + 4)].SequenceEqual("data"u8))
            {
                var length = size < 0 || body + size > wav.Length ? wav.Length - body : size;
                length -= length % 2;
                return (wav.Slice(body, length).ToArray(), sampleRate ?? SpeechInSampleRate);
            }

            position = body + size + (size & 1);
        }

        throw new InvalidDataException("WAV-filen har ingen lyd.");
    }

    /// <summary>PCM16 som samples i [-1, 1].</summary>
    public static float[] ToFloat(ReadOnlySpan<byte> pcm16)
    {
        var samples = new float[pcm16.Length / 2];
        for (var i = 0; i < samples.Length; i++)
        {
            samples[i] = BinaryPrimitives.ReadInt16LittleEndian(pcm16[(i * 2)..]) / 32768f;
        }

        return samples;
    }

    /// <summary>Det højeste udslag i PCM16 mono i dBFS (0 er fuldt udslag). -120 for stilhed og tom lyd.</summary>
    public static double PeakDbfs(ReadOnlySpan<byte> pcm16)
    {
        var count = pcm16.Length / 2;
        var peak = 0;
        for (var i = 0; i < count; i++)
        {
            peak = Math.Max(peak, Math.Abs((int)BinaryPrimitives.ReadInt16LittleEndian(pcm16[(i * 2)..])));
        }

        return peak == 0 ? -120 : 20 * Math.Log10(peak / 32768.0);
    }

    /// <summary>Varigheden af PCM16 mono i millisekunder.</summary>
    public static int DurationMs(int pcm16Bytes, int sampleRate) => sampleRate <= 0 ? 0 : (int)((long)pcm16Bytes / 2 * 1000 / sampleRate);
}
