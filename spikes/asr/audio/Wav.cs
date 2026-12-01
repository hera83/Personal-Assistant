using System.Text;

namespace asr.Audio;

/// <summary>Læser og skriver WAV. Læsning giver altid 16 kHz mono float i [-1, 1], uanset filens format.</summary>
public static class Wav
{
    public const int SampleRate = 16000;

    public sealed record Info(int SampleRate, int Channels, int BitsPerSample, int Format, double Seconds);

    public static float[] Read(string path) => Read(path, out _);

    public static float[] Read(string path, out Info info)
    {
        using var reader = new BinaryReader(File.OpenRead(path));
        if (new string(reader.ReadChars(4)) != "RIFF") throw new InvalidDataException($"{path} er ikke en RIFF-fil.");
        reader.ReadInt32();
        if (new string(reader.ReadChars(4)) != "WAVE") throw new InvalidDataException($"{path} er ikke en WAVE-fil.");

        int format = 0, channels = 0, rate = 0, bits = 0;
        byte[]? data = null;
        while (reader.BaseStream.Position + 8 <= reader.BaseStream.Length)
        {
            var id = new string(reader.ReadChars(4));
            var size = reader.ReadInt32();
            if (id == "fmt ")
            {
                format = reader.ReadInt16();
                channels = reader.ReadInt16();
                rate = reader.ReadInt32();
                reader.ReadInt32();
                reader.ReadInt16();
                bits = reader.ReadInt16();
                reader.BaseStream.Seek(size - 16, SeekOrigin.Current);
            }
            else if (id == "data")
            {
                data = reader.ReadBytes((int)Math.Min(size, reader.BaseStream.Length - reader.BaseStream.Position));
            }
            else
            {
                reader.BaseStream.Seek(size + (size & 1), SeekOrigin.Current);
            }
        }

        if (data is null || channels == 0) throw new InvalidDataException($"{path} har ingen lyddata.");

        var bytesPerSample = bits / 8;
        var frames = data.Length / (bytesPerSample * channels);
        var mono = new float[frames];
        for (var i = 0; i < frames; i++)
        {
            double sum = 0;
            for (var c = 0; c < channels; c++)
            {
                var o = (i * channels + c) * bytesPerSample;
                sum += (format, bits) switch
                {
                    (1, 16) => BitConverter.ToInt16(data, o) / 32768.0,
                    (1, 8) => (data[o] - 128) / 128.0,
                    (1, 24) => ((data[o] | (data[o + 1] << 8) | (data[o + 2] << 16)) << 8 >> 8) / 8388608.0,
                    (1, 32) => BitConverter.ToInt32(data, o) / 2147483648.0,
                    (3, 32) => BitConverter.ToSingle(data, o),
                    _ => throw new NotSupportedException($"WAV-format {format}/{bits} bit understøttes ikke.")
                };
            }

            mono[i] = (float)(sum / channels);
        }

        info = new Info(rate, channels, bits, format, (double)frames / rate);
        return rate == SampleRate ? mono : Resample(mono, rate, SampleRate);
    }

    /// <summary>Skriver 16 kHz mono PCM16.</summary>
    public static void Write(string path, float[] samples)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var writer = new BinaryWriter(File.Create(path), Encoding.ASCII);
        var dataBytes = samples.Length * 2;
        writer.Write("RIFF".ToCharArray());
        writer.Write(36 + dataBytes);
        writer.Write("WAVE".ToCharArray());
        writer.Write("fmt ".ToCharArray());
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)1);
        writer.Write(SampleRate);
        writer.Write(SampleRate * 2);
        writer.Write((short)2);
        writer.Write((short)16);
        writer.Write("data".ToCharArray());
        writer.Write(dataBytes);
        foreach (var s in samples)
        {
            writer.Write((short)Math.Clamp(Math.Round(s * 32767.0), -32768, 32767));
        }
    }

    private static float[] Resample(float[] input, int from, int to)
    {
        var length = (int)((long)input.Length * to / from);
        var output = new float[length];
        var ratio = (double)from / to;
        for (var i = 0; i < length; i++)
        {
            var position = i * ratio;
            var index = (int)position;
            var fraction = (float)(position - index);
            var a = input[Math.Min(index, input.Length - 1)];
            var b = input[Math.Min(index + 1, input.Length - 1)];
            output[i] = a + (b - a) * fraction;
        }

        return output;
    }
}
