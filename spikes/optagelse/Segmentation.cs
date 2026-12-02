using api.Infrastructure.Meetings;

namespace optagelse;

/// <summary>
/// Måler, hvad opdelingen i ytringer (MeetingSegmenter) gør ved talen i et rum: hvor stor en del af talen, der kommer med i en ytring, og
/// hvor meget af starten og slutningen af hvert klip, der klippes af. Uden talegenkender, så den er hurtig. Kør:
/// segments [--clips 20] [--rooms ren,stoej,staerk-stoej,langt-vaek] [--files 1] (--files 1 måler også optagelserne fra browser-målingen)
/// </summary>
public static class Segmentation
{
    private const int Rate = 16000;

    public static void Run(Args args)
    {
        var clipCount = args.Int("clips", 20);
        var rooms = (args.Option("rooms") ?? string.Join(',', Rooms.Names)).Split(',', StringSplitOptions.RemoveEmptyEntries);
        var clips = Clips.Load(clipCount);
        var cleanClips = clips.Select(x => asr.Audio.Wav.Read(x.Path)).ToList();
        var clean = Rooms.Concatenate(cleanClips, gapSeconds: 1.0, leadSeconds: 1.5, tailSeconds: 1.0);

        // Hvor hvert klip ligger i den lange lyd (samples).
        var truth = new List<(int Start, int End)>();
        var position = (int)(1.5 * Rate);
        foreach (var clip in cleanClips)
        {
            truth.Add((position, position + clip.Length));
            position += clip.Length + Rate;
        }

        Log.Line($"{clips.Count} klip, {clean.Length / (double)Rate:0} s. Forventet: {truth.Count} ytringer.");
        using var csv = new CsvFile(Path.Combine(Paths.Results, $"segments-{Log.Stamp()}.csv"),
            "room", "source", "segments", "segmentSeconds", "speechCoveredPct", "medianLostStartMs", "p90LostStartMs", "medianLostEndMs", "p90LostEndMs");
        foreach (var room in rooms)
        {
            var heard = Rooms.Apply(room, clean);
            Measure(csv, room, "direkte", heard, truth, 0);
            if (args.Int("files", 0) != 1) continue;
            foreach (var condition in new[] { "browser-støjdæmpning-fra", "browser-støjdæmpning-til" })
            {
                var path = Path.Combine(Paths.Data, "browser", $"{room}-{condition}.wav");
                if (!File.Exists(path)) continue;
                var capture = asr.Audio.Wav.Read(path);
                Measure(csv, room, condition, capture, truth, Offset(heard, capture));
            }
        }
    }

    private static void Measure(CsvFile csv, string room, string source, float[] audio, List<(int Start, int End)> truth, int offset)
    {
        var segmenter = new MeetingSegmenter();
        var pcm = Codec.ToPcm(audio);
        var bytes = new byte[pcm.Length * 2];
        Buffer.BlockCopy(pcm, 0, bytes, 0, bytes.Length);
        var segments = new List<(int Start, int End)>();
        void Take(MeetingAudioSegment segment) => segments.Add(((int)(segment.StartMs * Rate / 1000), (int)(segment.EndMs * Rate / 1000)));
        for (var at = 0; at < bytes.Length; at += 640)
        {
            foreach (var segment in segmenter.Add(bytes.AsSpan(at, Math.Min(640, bytes.Length - at)))) Take(segment);
        }

        if (segmenter.Flush() is { } last) Take(last);

        long speech = 0, covered = 0;
        var lostStart = new List<double>();
        var lostEnd = new List<double>();
        foreach (var (start, end) in truth)
        {
            var s = start + offset;
            var e = end + offset;
            speech += e - s;
            covered += segments.Sum(x => Math.Max(0, Math.Min(e, x.End) - Math.Max(s, x.Start)));
            var first = segments.Where(x => x.End > s && x.Start < e).OrderBy(x => x.Start).Cast<(int Start, int End)?>().FirstOrDefault();
            var final = segments.Where(x => x.End > s && x.Start < e).OrderBy(x => x.End).Cast<(int Start, int End)?>().LastOrDefault();
            lostStart.Add(first is { } f ? Math.Max(0, f.Start - s) * 1000.0 / Rate : (e - s) * 1000.0 / Rate);
            lostEnd.Add(final is { } l ? Math.Max(0, e - l.End) * 1000.0 / Rate : (e - s) * 1000.0 / Rate);
        }

        var seconds = segments.Sum(x => x.End - x.Start) / (double)Rate;
        var coverage = 100.0 * Math.Min(covered, speech) / speech;
        Log.Line($"{room,-12} {source,-26} {segments.Count,3} ytringer, {seconds,5:0} s, {coverage,5:0.0} % af talen med, klippet af i starten median {Median(lostStart),4:0} ms (p90 {P90(lostStart):0}), i slutningen median {Median(lostEnd):0} ms (p90 {P90(lostEnd):0})");
        csv.Row(room, source, segments.Count, seconds, coverage, Median(lostStart), P90(lostStart), Median(lostEnd), P90(lostEnd));
    }

    private static double Median(List<double> values) => values.Order().ElementAt(values.Count / 2);

    private static double P90(List<double> values) => values.Order().ElementAt((int)(values.Count * 0.9));

    /// <summary>Hvor mange samples optagelsen ligger forskudt i forhold til facit (envelopen af 20 ms-rammer, de bedste ±2 s).</summary>
    internal static int Offset(float[] reference, float[] capture)
    {
        static double[] Envelope(float[] audio) =>
            Enumerable.Range(0, audio.Length / 320).Select(i => Rooms.Dbfs(Rooms.Rms(audio, i * 320, 320))).ToArray();
        var a = Envelope(reference);
        var b = Envelope(capture);
        var best = (Lag: 0, Score: double.MinValue);
        for (var lag = -100; lag <= 100; lag++)
        {
            double sum = 0;
            var count = 0;
            for (var i = 0; i < a.Length; i++)
            {
                var j = i + lag;
                if (j < 0 || j >= b.Length) continue;
                sum += Math.Max(a[i], -60) * Math.Max(b[j], -60);
                count++;
            }

            var score = sum / Math.Max(1, count);
            if (score > best.Score) best = (lag, score);
        }

        return best.Lag * 320;
    }
}
