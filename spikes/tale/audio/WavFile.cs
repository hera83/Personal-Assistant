using System.Buffers.Binary;

namespace tale.Audio;

/// <summary>Mono PCM16-lyd i hukommelsen. Al lyd i spiket omregnes til dette format.</summary>
public sealed class PcmAudio(short[] samples, int sampleRate)
{
    public short[] Samples { get; } = samples;
    public int SampleRate { get; } = sampleRate;
    public double DurationSeconds => (double)Samples.Length / SampleRate;

    public PcmAudio To16k() => SampleRate == 16000 ? this : new PcmAudio(WavFile.Resample(Samples, SampleRate, 16000), 16000);

    public byte[] ToWav() => WavFile.Write(Samples, SampleRate);

    public static PcmAudio FromFloat(float[] samples, int sampleRate) =>
        new(samples.Select(x => (short)Math.Clamp(x * 32767f, short.MinValue, short.MaxValue)).ToArray(), sampleRate);

    public static PcmAudio Silence(double seconds, int sampleRate = 16000) => new(new short[(int)(seconds * sampleRate)], sampleRate);

    public static PcmAudio Concat(IEnumerable<PcmAudio> parts)
    {
        var list = parts.Select(x => x.To16k()).ToList();
        return new PcmAudio(list.SelectMany(x => x.Samples).ToArray(), 16000);
    }
}

/// <summary>Læser og skriver RIFF/WAVE (PCM16 og float32, mono eller stereo) og resampler lineært.</summary>
public static class WavFile
{
    public static PcmAudio Read(byte[] wav)
    {
        if (wav.Length < 44 || wav[0] != 'R' || wav[1] != 'I' || wav[2] != 'F' || wav[3] != 'F')
        {
            throw new InvalidDataException("Ikke en WAV-fil.");
        }

        int format = 1, channels = 1, rate = 16000, bits = 16;
        var pos = 12;
        while (pos + 8 <= wav.Length)
        {
            var id = System.Text.Encoding.ASCII.GetString(wav, pos, 4);
            var size = BinaryPrimitives.ReadInt32LittleEndian(wav.AsSpan(pos + 4));
            var body = pos + 8;
            if (id == "fmt ")
            {
                format = BinaryPrimitives.ReadInt16LittleEndian(wav.AsSpan(body));
                channels = BinaryPrimitives.ReadInt16LittleEndian(wav.AsSpan(body + 2));
                rate = BinaryPrimitives.ReadInt32LittleEndian(wav.AsSpan(body + 4));
                bits = BinaryPrimitives.ReadInt16LittleEndian(wav.AsSpan(body + 14));
                if (format == 0xFFFE && size >= 26)
                {
                    format = BinaryPrimitives.ReadInt16LittleEndian(wav.AsSpan(body + 24));
                }
            }
            else if (id == "data")
            {
                var length = Math.Min(size < 0 ? wav.Length - body : size, wav.Length - body);
                return new PcmAudio(Decode(wav.AsSpan(body, length), format, channels, bits), rate);
            }

            pos = body + size + (size & 1);
        }

        throw new InvalidDataException("WAV-filen har ingen data-chunk.");
    }

    private static short[] Decode(ReadOnlySpan<byte> data, int format, int channels, int bits)
    {
        var bytesPerSample = bits / 8;
        var frames = data.Length / (bytesPerSample * channels);
        var result = new short[frames];
        for (var i = 0; i < frames; i++)
        {
            double sum = 0;
            for (var c = 0; c < channels; c++)
            {
                var offset = (i * channels + c) * bytesPerSample;
                sum += (format, bits) switch
                {
                    (1, 16) => BinaryPrimitives.ReadInt16LittleEndian(data[offset..]),
                    (3, 32) => BinaryPrimitives.ReadSingleLittleEndian(data[offset..]) * 32767.0,
                    (1, 32) => BinaryPrimitives.ReadInt32LittleEndian(data[offset..]) / 65536.0,
                    (1, 8) => (data[offset] - 128) * 256.0,
                    _ => throw new InvalidDataException($"WAV-formatet {format}/{bits} bit understøttes ikke.")
                };
            }

            result[i] = (short)Math.Clamp(sum / channels, short.MinValue, short.MaxValue);
        }

        return result;
    }

    public static byte[] Write(short[] samples, int sampleRate)
    {
        var data = samples.Length * 2;
        var wav = new byte[44 + data];
        void Ascii(int at, string s) => System.Text.Encoding.ASCII.GetBytes(s).CopyTo(wav, at);
        Ascii(0, "RIFF");
        BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(4), 36 + data);
        Ascii(8, "WAVE");
        Ascii(12, "fmt ");
        BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(16), 16);
        BinaryPrimitives.WriteInt16LittleEndian(wav.AsSpan(20), 1);
        BinaryPrimitives.WriteInt16LittleEndian(wav.AsSpan(22), 1);
        BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(24), sampleRate);
        BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(28), sampleRate * 2);
        BinaryPrimitives.WriteInt16LittleEndian(wav.AsSpan(32), 2);
        BinaryPrimitives.WriteInt16LittleEndian(wav.AsSpan(34), 16);
        Ascii(36, "data");
        BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(40), data);
        Buffer.BlockCopy(samples, 0, wav, 44, data);
        return wav;
    }

    /// <summary>Lineær resampling. God nok til tale-til-tekst, ikke til musik.</summary>
    public static short[] Resample(short[] input, int from, int to)
    {
        if (from == to || input.Length == 0)
        {
            return input;
        }

        var length = (int)((long)input.Length * to / from);
        var output = new short[length];
        var step = (double)from / to;
        for (var i = 0; i < length; i++)
        {
            var x = i * step;
            var i0 = (int)x;
            var i1 = Math.Min(i0 + 1, input.Length - 1);
            var t = x - i0;
            output[i] = (short)(input[i0] * (1 - t) + input[i1] * t);
        }

        return output;
    }
}
