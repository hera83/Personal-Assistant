using System.Collections.Concurrent;
using System.Diagnostics;
using api.Infrastructure.Meetings;

namespace optagelse;

/// <summary>
/// Step 32: hvad hver kandidat til opdeling af lyden i ytringer gør ved talen, uden talegenkender (hurtigt). For hvert spor og hvert rum:
/// dækning, hvad der klippes af, falske ytringer, forsinkelse og belastning. Kør:
/// opdeling [--set tuning|holdout] [--candidates baseline,e-kopi,... | all | e- | s- | h-] [--rooms ren,stoej,staerk-stoej,langt-vaek] [--noise 1] [--parallel 1]
/// </summary>
public static class Opdeling
{
    private const int Rate = Rooms.SampleRate;

    public static readonly string[] AllRooms = Rooms.Names;

    public sealed record Run(List<MeetingAudioSegment> Segments, List<long> EmitMs, double WallSeconds);

    public sealed record Score(
        double Coverage, double ActiveCoverage, double LostStartMedian, double LostStartP90, double LostEndMedian, double LostEndP90,
        int Segments, double SegmentSeconds, double LongestSeconds, int Cuts, double NonSpeechSeconds, int FalseSegments, int EventSegments,
        int ClickSegments, double DelayMedian, double DelayP90);

    /// <summary>Støjens frø. Det udeholdte sæt (klip 41-60) får et andet frø end det, kandidaterne blev tunet på.</summary>
    public static int Seed(string set) => set switch { "holdout" => 4242, "holdout2" => 5151, _ => 2026 };

    public static List<Track> TuningTracks() =>
    [
        Scenarios.Dense("taet-1-20", Clips.Range(0, 20)),
        Scenarios.Dense("taet-21-40", Clips.Range(20, 20)),
        Scenarios.Meeting("moede-1-20", Clips.Range(0, 20), 11),
        Scenarios.Meeting("moede-21-40", Clips.Range(20, 20), 12)
    ];

    /// <summary>Klip 41-60: aldrig brugt til at tune. Måles kun til sidst.</summary>
    public static List<Track> HoldoutTracks() =>
    [
        Scenarios.Dense("taet-41-60", Clips.Range(40, 20)),
        Scenarios.Meeting("moede-41-60", Clips.Range(40, 20), 13)
    ];

    /// <summary>
    /// Den anden udeholdte måling (efter at den første viste en svaghed i forstærkningen, som blev rettet): de samme klip 41-60, men et andet
    /// arrangement af mødet (andre pauser, talere og støjhændelser) og andre støjfrø. Klippene er ikke længere helt nye.
    /// </summary>
    public static List<Track> Holdout2Tracks() =>
    [
        Scenarios.Dense("taet-41-60", Clips.Range(40, 20)),
        Scenarios.Meeting("moede-41-60b", Clips.Range(40, 20), 14)
    ];

    public static List<Track> TracksFor(string set) => set switch { "holdout" => HoldoutTracks(), "holdout2" => Holdout2Tracks(), _ => TuningTracks() };

    public static byte[] ToBytes(float[] audio)
    {
        var pcm = Codec.ToPcm(audio);
        var bytes = new byte[pcm.Length * 2];
        Buffer.BlockCopy(pcm, 0, bytes, 0, bytes.Length);
        return bytes;
    }

    /// <summary>Lyden i rammer på 20 ms (som fra websocket'en), og hvornår hver ytring blev sendt (lyd modtaget, ms).</summary>
    public static Run Feed(ISegmenter segmenter, byte[] bytes)
    {
        var segments = new List<MeetingAudioSegment>();
        var emit = new List<long>();
        var watch = Stopwatch.StartNew();
        for (var offset = 0; offset < bytes.Length; offset += 640)
        {
            foreach (var segment in segmenter.Add(bytes.AsSpan(offset, Math.Min(640, bytes.Length - offset))))
            {
                segments.Add(segment);
                emit.Add(segmenter.ProcessedMs);
            }
        }

        foreach (var segment in segmenter.Flush())
        {
            segments.Add(segment);
            emit.Add(segmenter.ProcessedMs);
        }

        watch.Stop();
        return new Run(segments, emit, watch.Elapsed.TotalSeconds);
    }

    public static Score Evaluate(Track track, Run run)
    {
        var segments = run.Segments.Select((x, i) => (Start: (int)(x.StartMs * Rate / 1000), End: (int)(x.EndMs * Rate / 1000), Emit: run.EmitMs[i])).ToList();
        long speech = 0, covered = 0;
        var lostStart = new List<double>();
        var lostEnd = new List<double>();
        var delays = new List<double>();
        long activeFrames = 0, activeCovered = 0;
        foreach (var clip in track.Clips)
        {
            speech += clip.End - clip.Start;
            covered += segments.Sum(x => Math.Max(0, Math.Min(clip.End, x.End) - Math.Max(clip.Start, x.Start)));
            var overlapping = segments.Where(x => x.End > clip.Start && x.Start < clip.End).ToList();
            var first = overlapping.OrderBy(x => x.Start).Cast<(int Start, int End, long Emit)?>().FirstOrDefault();
            var last = overlapping.OrderBy(x => x.End).Cast<(int Start, int End, long Emit)?>().LastOrDefault();
            lostStart.Add(first is { } f ? Math.Max(0, f.Start - clip.Start) * 1000.0 / Rate : (clip.End - clip.Start) * 1000.0 / Rate);
            lostEnd.Add(last is { } l ? Math.Max(0, clip.End - l.End) * 1000.0 / Rate : (clip.End - clip.Start) * 1000.0 / Rate);
            if (last is { } done && done.End >= clip.End - Rate / 10)
            {
                delays.Add(done.Emit - clip.End * 1000.0 / Rate);
            }

            // Aktive rammer: dem, der ligger inden for 30 dB af klippets højeste niveau (pauser i klippet tæller ikke).
            var levels = new List<(int Center, double Level)>();
            for (var at = clip.Start; at + 320 <= clip.End; at += 320)
            {
                levels.Add((at + 160, Rooms.Dbfs(Rooms.Rms(track.Clean, at, 320))));
            }

            var peak = levels.Count == 0 ? 0 : levels.Max(x => x.Level);
            foreach (var (center, level) in levels.Where(x => x.Level > peak - 30))
            {
                activeFrames++;
                if (segments.Any(x => center >= x.Start && center < x.End))
                {
                    activeCovered++;
                }
            }
        }

        double nonSpeech = 0;
        var falseSegments = 0;
        var eventSegments = 0;
        var clickSegments = 0;
        foreach (var x in segments)
        {
            var near = track.Clips.Sum(c => Math.Max(0, Math.Min(x.End, c.End + Rate / 2) - Math.Max(x.Start, c.Start - Rate / 2)));
            nonSpeech += Math.Max(0, x.End - x.Start - near) / (double)Rate;
            if (!track.Clips.Any(c => x.End > c.Start && x.Start < c.End))
            {
                falseSegments++;
                var hit = track.Events.FirstOrDefault(e => x.End > e.Start && x.Start < e.End);
                if (hit is { Kind: "clicks" })
                {
                    clickSegments++;
                }
                else if (hit is not null)
                {
                    eventSegments++;
                }
            }
        }

        var lengths = segments.Select(x => (x.End - x.Start) / (double)Rate).ToList();
        return new Score(
            100.0 * Math.Min(covered, speech) / speech,
            100.0 * activeCovered / Math.Max(1, activeFrames),
            Median(lostStart), Percentile(lostStart, 0.9), Median(lostEnd), Percentile(lostEnd, 0.9),
            segments.Count, lengths.Sum(), lengths.Count == 0 ? 0 : lengths.Max(), lengths.Count(x => x >= 27.9), nonSpeech,
            falseSegments, eventSegments, clickSegments, delays.Count == 0 ? -1 : Median(delays), delays.Count == 0 ? -1 : Percentile(delays, 0.9));
    }

    public static double Median(List<double> values) => values.Count == 0 ? 0 : values.Order().ElementAt(values.Count / 2);

    public static double Percentile(List<double> values, double fraction) =>
        values.Count == 0 ? 0 : values.Order().ElementAt(Math.Min(values.Count - 1, (int)(values.Count * fraction)));

    public static List<string> Select(string? spec)
    {
        var names = Candidates.Names.ToList();
        if (string.IsNullOrWhiteSpace(spec) || spec == "all")
        {
            return names;
        }

        var result = new List<string>();
        foreach (var part in spec.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            if (names.Contains(part))
            {
                result.Add(part);
            }
            else
            {
                result.AddRange(names.Where(x => x.StartsWith(part, StringComparison.Ordinal)));
            }
        }

        return result.Distinct().ToList();
    }

    public sealed record Row(string Candidate, string Track, string Room, Score Score, double Rtf);

    public sealed record NoiseRow(string Candidate, string Track, double Seconds, int Segments, double Per10Min, bool Gated, double Rtf);

    public static void Command(Args args)
    {
        var set = args.Option("set") ?? "tuning";
        var tracks = TracksFor(set);
        var rooms = (args.Option("rooms") ?? string.Join(',', AllRooms)).Split(',', StringSplitOptions.RemoveEmptyEntries);
        var names = Select(args.Option("candidates") ?? (set.StartsWith("holdout") ? "baseline" : "all"));
        var withNoise = args.Int("noise", 1) == 1 && (args.Option("source") ?? "direkte") == "direkte";
        var shifts = new Dictionary<(string Track, string Room), int>();
        var parallel = Math.Max(1, args.Int("parallel", 1));
        Log.Line($"{set}: {tracks.Count} spor, {rooms.Length} rum, {names.Count} kandidater, støjspor {(withNoise ? "med" : "uden")}, {parallel} ad gangen.");

        // --source browser-fra|browser-til: optagelserne fra step 30 (kun sporet taet-1-20), med facit forskudt, så de passer.
        var source = args.Option("source") ?? "direkte";
        var heard = new Dictionary<(string Track, string Room), byte[]>();
        if (source != "direkte")
        {
            tracks = tracks.Where(x => x.Name == "taet-1-20").ToList();
        }

        for (var i = 0; i < tracks.Count; i++)
        {
            foreach (var room in rooms)
            {
                if (source == "direkte")
                {
                    heard[(tracks[i].Name, room)] = ToBytes(Scenarios.Hear(tracks[i], room, Seed(set)).Mix);
                }
                else
                {
                    var (audio, offset) = OpdelingWer.Load(tracks[i], room, source);
                    heard[(tracks[i].Name, room)] = ToBytes(audio);
                    shifts[(tracks[i].Name, room)] = offset;
                }
            }
        }

        var noise = new List<(Scenarios.NoiseOnly Track, byte[] Bytes)>();
        if (withNoise)
        {
            var reference = TuningTracks()[0].Clean;
            noise = Scenarios.NoiseTracks(reference, Clips.Range(20, 20), Seed(set)).Select(x => (x, ToBytes(x.Audio))).ToList();
        }

        var rows = new ConcurrentBag<Row>();
        var noiseRows = new ConcurrentBag<NoiseRow>();
        var done = 0;
        Parallel.ForEach(names, new ParallelOptions { MaxDegreeOfParallelism = parallel }, name =>
        {
            foreach (var track in tracks)
            {
                foreach (var room in rooms)
                {
                    using var segmenter = Candidates.Create(name);
                    var bytes = heard[(track.Name, room)];
                    var run = Feed(segmenter, bytes);
                    var shifted = shifts.TryGetValue((track.Name, room), out var shift) ? track.Shifted(shift) : track;
                    rows.Add(new Row(name, track.Name, room, Evaluate(shifted, run), run.WallSeconds / (bytes.Length / 32000.0)));
                }
            }

            foreach (var (track, bytes) in noise)
            {
                using var segmenter = Candidates.Create(name);
                var run = Feed(segmenter, bytes);
                var seconds = bytes.Length / 32000.0;
                noiseRows.Add(new NoiseRow(name, track.Name, seconds, run.Segments.Count, run.Segments.Count * 600.0 / seconds, track.Gated, run.WallSeconds / seconds));
            }

            Log.Line($"{Interlocked.Increment(ref done)}/{names.Count} {name}");
        });

        var stamp = Log.Stamp() + (source == "direkte" ? string.Empty : "-" + source);
        using (var csv = new CsvFile(Path.Combine(Paths.Results, $"opdeling-{set}-{stamp}.csv"),
                   "candidate", "track", "room", "coverage", "activeCoverage", "lostStartMedianMs", "lostStartP90Ms", "lostEndMedianMs", "lostEndP90Ms",
                   "segments", "segmentSeconds", "longestSeconds", "cuts", "nonSpeechSeconds", "falseSegments", "eventSegments", "clickSegments",
                   "delayMedianMs", "delayP90Ms", "rtf"))
        {
            foreach (var r in rows.OrderBy(x => x.Candidate).ThenBy(x => x.Track).ThenBy(x => x.Room))
            {
                var s = r.Score;
                csv.Row(r.Candidate, r.Track, r.Room, s.Coverage, s.ActiveCoverage, s.LostStartMedian, s.LostStartP90, s.LostEndMedian, s.LostEndP90,
                    s.Segments, s.SegmentSeconds, s.LongestSeconds, s.Cuts, s.NonSpeechSeconds, s.FalseSegments, s.EventSegments, s.ClickSegments,
                    s.DelayMedian, s.DelayP90, r.Rtf);
            }
        }

        using (var csv = new CsvFile(Path.Combine(Paths.Results, $"opdeling-stoej-{set}-{stamp}.csv"),
                   "candidate", "track", "seconds", "segments", "per10Min", "gated", "rtf"))
        {
            foreach (var r in noiseRows.OrderBy(x => x.Candidate).ThenBy(x => x.Track))
            {
                csv.Row(r.Candidate, r.Track, r.Seconds, r.Segments, r.Per10Min, r.Gated ? 1 : 0, r.Rtf);
            }
        }

        Summary(rows.ToList(), noiseRows.ToList(), rooms, Path.Combine(Paths.Results, $"opdeling-oversigt-{set}-{stamp}.csv"));
    }

    private sealed record Line(string Candidate, Dictionary<string, double> Coverage, double ActiveCoverage, double Objective, double FalsePer10, int Events, double Delay, double Rtf);

    private static void Summary(List<Row> rows, List<NoiseRow> noise, string[] rooms, string path)
    {
        var lines = new List<Line>();
        foreach (var group in rows.GroupBy(x => x.Candidate))
        {
            var coverage = rooms.ToDictionary(r => r, r => group.Where(x => x.Room == r).Average(x => x.Score.Coverage));
            var hard = new[] { "stoej", "staerk-stoej", "langt-vaek" }.Where(rooms.Contains).ToList();
            var objective = hard.Count == 0 ? 0 : hard.Average(r => coverage[r]);
            var delays = group.Where(x => x.Score.DelayMedian >= 0).Select(x => x.Score.DelayMedian).ToList();
            var falseRate = noise.Where(x => x.Candidate == group.Key && x.Gated).Select(x => x.Per10Min).DefaultIfEmpty(0).Max();
            lines.Add(new Line(group.Key, coverage, group.Average(x => x.Score.ActiveCoverage), objective, falseRate,
                group.Sum(x => x.Score.EventSegments), delays.Count == 0 ? -1 : Median(delays), Median(group.Select(x => x.Rtf).ToList())));
        }

        var baseline = lines.FirstOrDefault(x => x.Candidate == "baseline");
        using var csv = new CsvFile(path, "candidate", "ren", "stoej", "staerk-stoej", "langt-vaek", "objective", "activeCoverage", "falsePer10Min", "eventSegments",
            "delayMedianMs", "rtf", "g1", "g2", "g3", "g4");
        Log.Line("");
        Log.Line($"{"kandidat",-34} {"ren",5} {"støj",5} {"hård",5} {"væk",5} {"mål",5} {"falske/10m",10} {"klap",4} {"forsink.",8} {"rtf",6}  porte");
        foreach (var line in lines.OrderByDescending(x => x.Objective))
        {
            bool Has(string r) => line.Coverage.ContainsKey(r);
            var g1 = baseline is null || !Has("ren") || line.Coverage["ren"] >= baseline.Coverage["ren"] - 0.5;
            var g2 = line.FalsePer10 <= 1 && line.Events == 0;
            var g3 = baseline is null || line.Delay < 0 || line.Delay <= baseline.Delay + 300;
            var g4 = line.Rtf <= 0.03;
            double Cov(string r) => Has(r) ? line.Coverage[r] : double.NaN;
            Log.Line($"{line.Candidate,-34} {Cov("ren"),5:0} {Cov("stoej"),5:0} {Cov("staerk-stoej"),5:0} {Cov("langt-vaek"),5:0} {line.Objective,5:0} {line.FalsePer10,10:0.0} {line.Events,4} {line.Delay,8:0} {line.Rtf,6:0.000}  {(g1 ? "1" : "-")}{(g2 ? "2" : "-")}{(g3 ? "3" : "-")}{(g4 ? "4" : "-")}");
            csv.Row(line.Candidate, Cov("ren"), Cov("stoej"), Cov("staerk-stoej"), Cov("langt-vaek"), line.Objective, line.ActiveCoverage, line.FalsePer10, line.Events,
                line.Delay, line.Rtf, g1 ? 1 : 0, g2 ? 1 : 0, g3 ? 1 : 0, g4 ? 1 : 0);
        }
    }
}
