namespace optagelse;

/// <summary>
/// Step 32, diagnosen: hvad koster talen i MeetingSegmenter? Gulvet, den regner ud, tegnes mod det sande støjniveau (kendt, fordi støjen er lagt
/// på af målingen), og for hver tærskel regnes ud, hvor stor en del af talens rammer der ville ligge over den. Så ses det, om det er gulvet
/// (der er for højt), marginen på 12 dB, mindstegrænsen på -50 dBFS eller pausen og mindstelængden, der koster talen. Kør:
/// floor [--rooms ren,stoej,staerk-stoej,langt-vaek]
/// </summary>
public static class Diagnose
{
    private const int Rate = Rooms.SampleRate;
    private const int Frame = 320;

    public static void Run(Args args)
    {
        var rooms = (args.Option("rooms") ?? string.Join(',', Rooms.Names)).Split(',', StringSplitOptions.RemoveEmptyEntries);
        var tracks = new[] { Scenarios.Dense("taet-1-20", Clips.Range(0, 20)), Scenarios.Meeting("moede-1-20", Clips.Range(0, 20), 11) };
        using var csv = new CsvFile(Path.Combine(Paths.Results, $"floor-{Log.Stamp()}.csv"),
            "track", "room", "noiseDbfs", "speechDbfs", "floorMedianDbfs", "floorMinusNoiseDb", "thresholdMedianDbfs",
            "aboveBaselinePct", "aboveIdeal12Pct", "aboveIdeal12NoMinPct", "aboveIdeal8Pct", "aboveIdeal6Pct", "coveragePct");
        Log.Line($"{"spor",-11} {"rum",-12} {"støj",6} {"tale",6} {"gulv",6} {"gulv-støj",9} {"tærskel",7} | {"over tærskel i dag",18} {"ideel +12",9} {"+12 uden -50",12} {"ideel +8",8} {"ideel +6",8} | {"dækning",7}");
        foreach (var track in tracks)
        {
            foreach (var room in rooms)
            {
                var heard = Scenarios.Hear(track, room);
                var bytes = Opdeling.ToBytes(heard.Mix);
                using var segmenter = new EnergySegmenter(new EnergyOptions("diagnose"));
                var floors = new List<double>();
                var segments = new List<api.Infrastructure.Meetings.MeetingAudioSegment>();
                var emit = new List<long>();
                for (var offset = 0; offset < bytes.Length; offset += 640)
                {
                    foreach (var segment in segmenter.Add(bytes.AsSpan(offset, Math.Min(640, bytes.Length - offset))))
                    {
                        segments.Add(segment);
                        emit.Add(segmenter.ProcessedMs);
                    }

                    floors.Add(segmenter.CurrentFloor);
                }

                foreach (var segment in segmenter.Flush())
                {
                    segments.Add(segment);
                    emit.Add(segmenter.ProcessedMs);
                }

                var coverage = Opdeling.Evaluate(track, new Opdeling.Run(segments, emit, 0)).Coverage;
                var frames = Math.Min(floors.Count, heard.Mix.Length / Frame);
                var noiseDb = Enumerable.Range(0, frames).Select(f => Rooms.Dbfs(Rooms.Rms(heard.Noise, Math.Max(0, f * Frame - Rate / 2), Math.Min(Rate, heard.Noise.Length - Math.Max(0, f * Frame - Rate / 2))))).ToArray();
                var hasNoise = room != "ren";

                var active = new List<int>();
                foreach (var clip in track.Clips)
                {
                    var levels = new List<(int Frame, double Level)>();
                    for (var at = clip.Start; at + Frame <= clip.End; at += Frame)
                    {
                        levels.Add((at / Frame, Rooms.Dbfs(Rooms.Rms(track.Clean, at, Frame))));
                    }

                    var peak = levels.Count == 0 ? 0 : levels.Max(x => x.Level);
                    active.AddRange(levels.Where(x => x.Level > peak - 30 && x.Frame < frames).Select(x => x.Frame));
                }

                double Pct(Func<int, double> threshold) =>
                    100.0 * active.Count(f => Rooms.Dbfs(Rooms.Rms(heard.Mix, f * Frame, Frame)) > threshold(f)) / Math.Max(1, active.Count);

                var aboveToday = Pct(f => Math.Max(floors[f] + 12, -50));
                var ideal12 = hasNoise ? Pct(f => Math.Max(noiseDb[f] + 12, -50)) : double.NaN;
                var ideal12NoMin = hasNoise ? Pct(f => noiseDb[f] + 12) : double.NaN;
                var ideal8 = hasNoise ? Pct(f => Math.Max(noiseDb[f] + 8, -50)) : double.NaN;
                var ideal6 = hasNoise ? Pct(f => Math.Max(noiseDb[f] + 6, -50)) : double.NaN;

                var floorMedian = Opdeling.Median(floors.Skip(500).ToList());
                var noiseMedian = hasNoise ? Opdeling.Median(noiseDb.Skip(500).ToList()) : double.NaN;
                var speechDb = Rooms.Dbfs(Rooms.ActiveRms(heard.Speech));
                var thresholdMedian = Opdeling.Median(floors.Skip(500).Select(x => Math.Max(x + 12, -50)).ToList());
                Log.Line($"{track.Name,-11} {room,-12} {noiseMedian,6:0.0} {speechDb,6:0.0} {floorMedian,6:0.0} {floorMedian - noiseMedian,9:0.0} {thresholdMedian,7:0.0} | {aboveToday,17:0}% {ideal12,8:0}% {ideal12NoMin,11:0}% {ideal8,7:0}% {ideal6,7:0}% | {coverage,6:0}%");
                csv.Row(track.Name, room, noiseMedian, speechDb, floorMedian, floorMedian - noiseMedian, thresholdMedian, aboveToday, ideal12, ideal12NoMin, ideal8, ideal6, coverage);
            }
        }

        PerClip(args);
    }

    /// <summary>
    /// Dækningen klip for klip i støjrummet (sporet taet-1-20) mod klippets eget signal/støj-forhold. Er forskellen på klippene stor (klippene er
    /// optaget af forskellige talere på forskelligt niveau), er det de stille klip, der forsvinder, og ikke et gulv, der er for højt.
    /// </summary>
    private static void PerClip(Args args)
    {
        var room = args.Option("clip-room") ?? "stoej";
        var names = (args.Option("clip-candidates") ?? "baseline,s-t0.50-p0.5").Split(',', StringSplitOptions.RemoveEmptyEntries);
        var set = args.Option("clip-set") ?? "tuning";
        var trackName = args.Option("clip-track") ?? "taet-1-20";
        var track = Opdeling.TracksFor(set).First(x => x.Name == trackName);
        var heard = Scenarios.Hear(track, room, Opdeling.Seed(set));
        var bytes = Opdeling.ToBytes(heard.Mix);
        var noiseDb = Rooms.Dbfs(Rooms.Rms(heard.Noise, 0, heard.Noise.Length));
        var coverage = new Dictionary<string, double[]>();
        foreach (var name in names)
        {
            using var segmenter = Candidates.Create(name);
            var run = Opdeling.Feed(segmenter, bytes);
            coverage[name] = track.Clips.Select(clip =>
            {
                var covered = run.Segments.Sum(x => Math.Max(0, Math.Min(clip.End, (int)(x.EndMs * Rate / 1000)) - Math.Max(clip.Start, (int)(x.StartMs * Rate / 1000))));
                return 100.0 * Math.Min(covered, clip.End - clip.Start) / (clip.End - clip.Start);
            }).ToArray();
        }

        Log.Line("");
        Log.Line($"Klip for klip i {trackName}, rummet {room} (støjen er {noiseDb:0.0} dBFS). Sorteret efter klippets niveau.");
        Log.Line($"{"klip",4} {"tale dBFS",9} {"S/N dB",6} {string.Join(' ', names.Select(x => $"{x,-14}"))}");
        using var csv = new CsvFile(Path.Combine(Paths.Results, $"floor-klip-{trackName}-{room}-{Log.Stamp()}.csv"), ["clip", "speechDbfs", "snrDb", .. names]);
        foreach (var clip in track.Clips.OrderBy(c => Rooms.Dbfs(Rooms.ActiveRms(track.Clean[c.Start..c.End]))))
        {
            var speech = Rooms.Dbfs(Rooms.ActiveRms(heard.Speech[clip.Start..clip.End]));
            Log.Line($"{clip.Index,4} {speech,9:0.0} {speech - noiseDb,6:0.0} {string.Join(' ', names.Select(x => $"{coverage[x][clip.Index],13:0}%"))}");
            csv.Row(new object?[] { clip.Index, speech, speech - noiseDb }.Concat(names.Select(x => (object?)coverage[x][clip.Index])).ToArray());
        }
    }
}
