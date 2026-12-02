namespace optagelse;

public sealed record ClipTruth(int Start, int End, int Index);

public sealed record EventTruth(int Start, int End, string Kind);

/// <summary>Et testspor: talen uden støj (med talernes niveau), hvor hvert klip ligger, og de støjhændelser, der ikke må blive til ytringer.</summary>
public sealed class Track
{
    public required string Name { get; init; }

    /// <summary>Talen uden rum og støj, men med hver talers niveau.</summary>
    public required float[] Clean { get; init; }

    public required List<ClipTruth> Clips { get; init; }

    public List<EventTruth> Events { get; init; } = [];

    /// <summary>En ventilator slår til midtvejs: støjen stiger 8 dB.</summary>
    public bool FanStep { get; init; }

    public required string Reference { get; init; }

    public double Seconds => Clean.Length / (double)Rooms.SampleRate;

    /// <summary>Sporet med facit forskudt, så det passer til en optagelse, der ligger forskudt (optagelserne fra browseren).</summary>
    public Track Shifted(int offset) => new()
    {
        Name = Name,
        Clean = Clean,
        Clips = Clips.Select(x => x with { Start = x.Start + offset, End = x.End + offset }).ToList(),
        Events = Events.Select(x => x with { Start = x.Start + offset, End = x.End + offset }).ToList(),
        FanStep = FanStep,
        Reference = Reference
    };
}

/// <summary>Det, mikrofonen hører: talen, støjen og støjhændelserne hver for sig og lagt sammen.</summary>
public sealed record Heard(float[] Speech, float[] Noise, float[] Events, float[] Mix);

public static class Scenarios
{
    private const int Rate = Rooms.SampleRate;

    public static readonly string[] EventKinds = ["clap", "clicks", "bump"];

    /// <summary>Klip efter hinanden med 1 s pause og 1,5 s stilhed først, som i step 30. Et værste tilfælde for et gulv, der følger de svageste dele af lyden.</summary>
    public static Track Dense(string name, List<Clip> clips)
    {
        var audio = clips.Select(x => asr.Audio.Wav.Read(x.Path)).ToList();
        var truths = new List<ClipTruth>();
        var position = (int)(1.5 * Rate);
        for (var i = 0; i < audio.Count; i++)
        {
            truths.Add(new ClipTruth(position, position + audio[i].Length, i));
            position += audio[i].Length + Rate;
        }

        return new Track
        {
            Name = name,
            Clean = Rooms.Concatenate(audio, gapSeconds: 1.0, leadSeconds: 1.5, tailSeconds: 1.0),
            Clips = truths,
            Reference = string.Join(' ', clips.Select(x => x.Reference))
        };
    }

    /// <summary>
    /// Et møde: tilfældige pauser på 0,3-6 s, tre lange stilheder på 20-40 s, to talere med 12 dB forskel, en ventilator, der slår til
    /// midtvejs, og støjhændelser (klap, tastaturklik, bump) i pauserne.
    /// </summary>
    public static Track Meeting(string name, List<Clip> clips, int seed)
    {
        var rng = new Random(seed);
        var audio = clips.Select(x => asr.Audio.Wav.Read(x.Path)).ToList();
        var samples = new List<float>(new float[3 * Rate]);
        var truths = new List<ClipTruth>();
        var events = new List<EventTruth>();
        var longAt = new HashSet<int> { clips.Count / 4, clips.Count / 2, clips.Count * 3 / 4 };
        var longIndex = 0;
        for (var i = 0; i < audio.Count; i++)
        {
            var gain = (float)Math.Pow(10, (rng.NextDouble() < 0.5 ? 0 : -12) / 20.0);
            var start = samples.Count;
            samples.AddRange(audio[i].Select(x => x * gain));
            truths.Add(new ClipTruth(start, samples.Count, i));

            if (i == audio.Count - 1)
            {
                samples.AddRange(new float[(int)(2.0 * Rate)]);
                break;
            }

            var isLong = longAt.Contains(i);
            var gapSeconds = isLong ? 20 + rng.NextDouble() * 20 : rng.NextDouble() < 0.6 ? 0.3 + rng.NextDouble() * 1.2 : 1.5 + rng.NextDouble() * 4.5;
            var gapStart = samples.Count;
            samples.AddRange(new float[(int)(gapSeconds * Rate)]);

            var kind = isLong ? EventKinds[longIndex++ % EventKinds.Length] : EventKinds[rng.Next(EventKinds.Length)];
            var length = EventSeconds(kind);
            if (gapSeconds >= length + 2.5 && events.Count < 8)
            {
                var at = gapStart + (int)((1.0 + rng.NextDouble() * (gapSeconds - length - 2.0)) * Rate);
                events.Add(new EventTruth(at, at + (int)(length * Rate), kind));
            }
        }

        return new Track
        {
            Name = name,
            Clean = [.. samples],
            Clips = truths,
            Events = events,
            FanStep = true,
            Reference = string.Join(' ', clips.Select(x => x.Reference))
        };
    }

    public static double EventSeconds(string kind) => kind switch { "clap" => 0.03, "clicks" => 1.2, _ => 0.25 };

    /// <summary>Rummet, som mikrofonen hører det. Uden støjhændelser og ventilator er det det samme som Rooms.Apply (step 30).</summary>
    public static Heard Hear(Track track, string room, int seed = 2026)
    {
        float[] speech;
        float[] noise;
        switch (room)
        {
            case "ren":
                speech = track.Clean;
                noise = new float[speech.Length];
                break;
            case "stoej":
                speech = track.Clean;
                noise = Noise(speech, 20, seed, track.FanStep);
                break;
            case "staerk-stoej":
                speech = track.Clean;
                noise = Noise(speech, 10, seed, track.FanStep);
                break;
            case "langt-vaek":
                speech = Rooms.ScalePeak(track.Clean, -35);
                noise = Noise(speech, 15, seed, track.FanStep);
                break;
            default:
                throw new ArgumentException($"Ukendt rum {room}.");
        }

        var events = new float[speech.Length];
        foreach (var e in track.Events)
        {
            AddEvent(events, e, seed);
        }

        var mix = new float[speech.Length];
        for (var i = 0; i < mix.Length; i++)
        {
            mix[i] = Math.Clamp(speech[i] + noise[i] + events[i], -1f, 1f);
        }

        return new Heard(speech, noise, events, mix);
    }

    /// <summary>Lyserød støj ved et signal/støj-forhold til de stykker, hvor der tales. Med ventilatortrin stiger støjen 8 dB midtvejs (en rampe på 2 s).</summary>
    public static float[] Noise(float[] speech, double snrDb, int seed, bool fanStep)
    {
        var noise = Rooms.Pink(new Random(seed), speech.Length);
        var noiseRms = Rooms.Rms(noise, 0, noise.Length);
        var gain = Rooms.ActiveRms(speech) / Math.Pow(10, snrDb / 20) / noiseRms;
        var rampStart = speech.Length / 2 - Rate;
        for (var i = 0; i < noise.Length; i++)
        {
            var step = 1.0;
            if (fanStep)
            {
                var t = Math.Clamp((i - rampStart) / (2.0 * Rate), 0, 1);
                step = Math.Pow(10, 8 * t / 20);
            }

            noise[i] = (float)(noise[i] * gain * step);
        }

        return noise;
    }

    private static void AddEvent(float[] target, EventTruth e, int seed)
    {
        var rng = new Random(seed + e.Start);
        switch (e.Kind)
        {
            case "clap":
                Burst(target, e.Start, (int)(0.030 * Rate), Dbfs(-10), 0.008, rng);
                break;
            case "clicks":
                var at = e.Start;
                for (var i = 0; i < 8; i++)
                {
                    Burst(target, at, (int)(0.015 * Rate), Dbfs(-28), 0.003, rng);
                    at += (int)((0.08 + rng.NextDouble() * 0.2) * Rate);
                }

                break;
            default:
                var length = (int)(0.25 * Rate);
                for (var i = 0; i < length && e.Start + i < target.Length; i++)
                {
                    var t = i / (double)Rate;
                    target[e.Start + i] += (float)(Dbfs(-18) * Math.Sin(2 * Math.PI * 70 * t) * Math.Exp(-t / 0.06) + (rng.NextDouble() * 2 - 1) * 0.01 * Math.Exp(-t / 0.06));
                }

                break;
        }
    }

    private static double Dbfs(double db) => Math.Pow(10, db / 20);

    private static void Burst(float[] target, int start, int length, double peak, double tau, Random rng)
    {
        for (var i = 0; i < length && start + i < target.Length; i++)
        {
            target[start + i] += (float)(peak * (rng.NextDouble() * 2 - 1) * Math.Exp(-i / (double)Rate / tau));
        }
    }

    public sealed record NoiseOnly(string Name, float[] Audio, bool Gated);

    /// <summary>
    /// Spor uden tale til at tælle falske ytringer: lyserød støj på samme niveau som rummet "støj" (20 dB) og "hård støj" (10 dB), brum
    /// (50 Hz med overtoner), tastaturklik og mumlen fra andre deltagere. Niveauet følger talens niveau i testmaterialet.
    /// </summary>
    public static List<NoiseOnly> NoiseTracks(float[] referenceSpeech, List<Clip> babbleClips, int seed = 2026)
    {
        var active = Rooms.ActiveRms(referenceSpeech);
        var result = new List<NoiseOnly>();

        float[] PinkAt(int seconds, double rms, int s)
        {
            var pink = Rooms.Pink(new Random(s), seconds * Rate);
            var gain = rms / Rooms.Rms(pink, 0, pink.Length);
            return pink.Select(x => (float)(x * gain)).ToArray();
        }

        result.Add(new NoiseOnly("pink20", PinkAt(600, active / 10, seed + 1), true));
        result.Add(new NoiseOnly("pink10", PinkAt(300, active / Math.Pow(10, 10 / 20.0), seed + 2), false));

        var hum = PinkAt(600, Dbfs(-55), seed + 3);
        var humRms = Dbfs(-38);
        var tone = new double[hum.Length];
        var weights = new[] { 1.0, 0.5, 0.3, 0.2 };
        for (var i = 0; i < tone.Length; i++)
        {
            var t = i / (double)Rate;
            for (var h = 0; h < weights.Length; h++)
            {
                tone[i] += weights[h] * Math.Sin(2 * Math.PI * 50 * (h + 1) * t);
            }
        }

        var toneRms = Math.Sqrt(tone.Average(x => x * x));
        for (var i = 0; i < hum.Length; i++)
        {
            hum[i] += (float)(tone[i] / toneRms * humRms);
        }

        result.Add(new NoiseOnly("hum", hum, true));

        var clicks = PinkAt(300, Dbfs(-55), seed + 4);
        var rng = new Random(seed + 5);
        for (var i = 0; i < 40; i++)
        {
            Burst(clicks, (int)(rng.NextDouble() * (clicks.Length - Rate)), (int)(0.015 * Rate), Dbfs(-28), 0.003, rng);
        }

        result.Add(new NoiseOnly("klik", clicks, true));

        // Mumlen: andre klip lagt oven på hinanden langt under talen, som samtaler i rummet ved siden af.
        var babble = new float[300 * Rate];
        var babbleAudio = babbleClips.Select(x => asr.Audio.Wav.Read(x.Path)).ToList();
        var brng = new Random(seed + 6);
        for (var voice = 0; voice < 6; voice++)
        {
            var at = (int)(brng.NextDouble() * 5 * Rate);
            while (at < babble.Length)
            {
                var clip = babbleAudio[brng.Next(babbleAudio.Count)];
                for (var i = 0; i < clip.Length && at + i < babble.Length; i++)
                {
                    babble[at + i] += clip[i];
                }

                at += clip.Length + (int)(brng.NextDouble() * 3 * Rate);
            }
        }

        var babbleGain = active * Dbfs(-26) / Rooms.Rms(babble, 0, babble.Length);
        result.Add(new NoiseOnly("mumlen", babble.Select(x => (float)(x * babbleGain)).ToArray(), false));
        return result;
    }
}
