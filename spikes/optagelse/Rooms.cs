namespace optagelse;

/// <summary>
/// De tre rum, talen optages i. Det er simulerede rum: FLEURS-klippene er læst op tæt på en mikrofon, så rummene lægger støj på og dæmper
/// talen. Støjen er lyserød (som susen fra ventilation, en projektor eller et fjernsyn i et andet rum), og signal/støj regnes ud fra de dele af
/// lyden, hvor der tales.
/// </summary>
public static class Rooms
{
    public const int SampleRate = 16000;

    public static readonly string[] Names = ["ren", "stoej", "staerk-stoej", "langt-vaek"];

    /// <summary>Rummene i kodek-målingen. "staerk-stoej" (10 dB) er så hård, at en talegenkender fejler uden kodek, og bruges kun i browser-målingen.</summary>
    public static readonly string[] CodecNames = ["ren", "stoej", "langt-vaek"];

    public static string Describe(string room) => room switch
    {
        "ren" => "klippet som det er (tale tæt på mikrofonen, næsten ingen støj)",
        "stoej" => "lyserød rumstøj, 20 dB under talen (et almindeligt kontor)",
        "staerk-stoej" => "lyserød rumstøj, 10 dB under talen (hårdt: en travl kantine)",
        "langt-vaek" => "talen dæmpet til -35 dBFS (spids) og lyserød støj 15 dB under den, som en deltager i den anden ende af et bord",
        _ => room
    };

    /// <summary>Lyden, som mikrofonen ville have hørt i rummet. Samme seed giver samme støj.</summary>
    public static float[] Apply(string room, float[] clean, int seed = 2026) => room switch
    {
        "ren" => clean,
        "stoej" => AddNoise(clean, 20, seed),
        "staerk-stoej" => AddNoise(clean, 10, seed),
        "langt-vaek" => AddNoise(ScalePeak(clean, -35), 15, seed),
        _ => throw new ArgumentException($"Ukendt rum {room}.")
    };

    /// <summary>Støj ved et givet signal/støj-forhold (dB) i forhold til de stykker, hvor der tales.</summary>
    public static float[] AddNoise(float[] speech, double snrDb, int seed)
    {
        var noise = Pink(new Random(seed), speech.Length);
        var noiseRms = Rms(noise, 0, noise.Length);
        var gain = ActiveRms(speech) / Math.Pow(10, snrDb / 20) / noiseRms;
        var result = new float[speech.Length];
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = (float)Math.Clamp(speech[i] + noise[i] * gain, -1, 1);
        }

        return result;
    }

    public static float[] ScalePeak(float[] samples, double peakDbfs)
    {
        var peak = samples.Max(Math.Abs);
        var gain = (float)(Math.Pow(10, peakDbfs / 20) / peak);
        return samples.Select(x => x * gain).ToArray();
    }

    /// <summary>RMS af de 20 ms-rammer, hvor niveauet er over -50 dBFS (der tales), så pauser ikke trækker niveauet ned.</summary>
    public static double ActiveRms(float[] samples)
    {
        const int frame = SampleRate / 50;
        double sum = 0;
        long count = 0;
        for (var offset = 0; offset + frame <= samples.Length; offset += frame)
        {
            var rms = Rms(samples, offset, frame);
            if (rms > 0.003)
            {
                sum += rms * rms * frame;
                count += frame;
            }
        }

        return count == 0 ? Rms(samples, 0, samples.Length) : Math.Sqrt(sum / count);
    }

    public static double Rms(float[] samples, int offset, int length)
    {
        if (length <= 0) return 0;
        double sum = 0;
        for (var i = offset; i < offset + length; i++) sum += (double)samples[i] * samples[i];
        return Math.Sqrt(sum / length);
    }

    public static double Dbfs(double rms) => rms < 1e-9 ? -120 : 20 * Math.Log10(rms);

    /// <summary>Lyserød støj med Paul Kellets filter.</summary>
    public static float[] Pink(Random rng, int length)
    {
        var result = new float[length];
        double b0 = 0, b1 = 0, b2 = 0, b3 = 0, b4 = 0, b5 = 0, b6 = 0;
        for (var i = 0; i < length; i++)
        {
            var white = rng.NextDouble() * 2 - 1;
            b0 = 0.99886 * b0 + white * 0.0555179;
            b1 = 0.99332 * b1 + white * 0.0750759;
            b2 = 0.96900 * b2 + white * 0.1538520;
            b3 = 0.86650 * b3 + white * 0.3104856;
            b4 = 0.55000 * b4 + white * 0.5329522;
            b5 = -0.7616 * b5 - white * 0.0168980;
            result[i] = (float)(b0 + b1 + b2 + b3 + b4 + b5 + b6 + white * 0.5362);
            b6 = white * 0.115926;
        }

        return result;
    }

    /// <summary>FLEURS-klippene efter hinanden med pauser imellem (og lidt stilhed først og sidst), som en lang optagelse.</summary>
    public static float[] Concatenate(IReadOnlyList<float[]> clips, double gapSeconds, double leadSeconds, double tailSeconds)
    {
        var gap = (int)(gapSeconds * SampleRate);
        var result = new List<float>(new float[(int)(leadSeconds * SampleRate)]);
        for (var i = 0; i < clips.Count; i++)
        {
            result.AddRange(clips[i]);
            result.AddRange(new float[i == clips.Count - 1 ? (int)(tailSeconds * SampleRate) : gap]);
        }

        return [.. result];
    }

    /// <summary>16 kHz til 48 kHz med et vinduesfiltreret sinc-filter, så den falske mikrofon får rene 48 kHz uden spejlfrekvenser.</summary>
    public static float[] Upsample3(float[] samples)
    {
        const int taps = 96;
        const double cutoff = 0.5 / 3 * 0.95;
        var kernel = new double[2 * taps + 1];
        for (var k = -taps; k <= taps; k++)
        {
            var sinc = k == 0 ? 2 * cutoff : Math.Sin(2 * Math.PI * cutoff * k) / (Math.PI * k);
            var window = 0.42 + 0.5 * Math.Cos(Math.PI * k / taps) + 0.08 * Math.Cos(2 * Math.PI * k / taps);
            kernel[k + taps] = sinc * window * 3;
        }

        var result = new float[samples.Length * 3];
        for (var n = 0; n < result.Length; n++)
        {
            double sum = 0;
            var first = (n - taps + 2) / 3;
            for (var m = Math.Max(0, first); m < samples.Length; m++)
            {
                var k = n - 3 * m;
                if (k < -taps) break;
                if (k > taps) continue;
                sum += samples[m] * kernel[k + taps];
            }

            result[n] = (float)sum;
        }

        return result;
    }
}
