namespace optagelse;

/// <summary>
/// Step 32: ordfejl (WER) for hver kandidat til opdeling. Samme vej som under et møde: lyden deles i ytringer, lydstyrken jævnes ud, og
/// hver ytring skrives ned af genkenderen (Silero VAD og rensning som i api). "facit" er klippenes rigtige grænser med 0,2 s luft. Kør:
/// opdeling-wer [model] --candidates baseline,facit,e-... [--set tuning|holdout] [--tracks moede-1-20,...] [--rooms stoej] [--source direkte|browser-fra|browser-til] [--threads 2]
/// </summary>
public static class OpdelingWer
{
    private const int Rate = Rooms.SampleRate;

    public static void Run(Args args)
    {
        var model = args.Positional.FirstOrDefault() ?? "parakeet-tdt-0.6b-v3-int8";
        var set = args.Option("set") ?? "tuning";
        var all = Opdeling.TracksFor(set);
        var wanted = (args.Option("tracks") ?? "moede-1-20").Split(',', StringSplitOptions.RemoveEmptyEntries);
        var tracks = all.Where(x => wanted.Contains(x.Name)).ToList();
        var rooms = (args.Option("rooms") ?? "stoej").Split(',', StringSplitOptions.RemoveEmptyEntries);
        var methods = (args.Option("candidates") ?? "baseline,facit").Split(',', StringSplitOptions.RemoveEmptyEntries);
        var source = args.Option("source") ?? "direkte";
        var tag = args.Option("tag") ?? "w";

        using var engine = new Engine(model, args.Int("threads", 2));
        engine.Transcribe(Scenarios.Hear(all[0], "ren").Mix[(Rate * 2)..(Rate * 10)]);
        using var csv = new CsvFile(Path.Combine(Paths.Results, $"opdeling-wer-{tag}-{model}-{Log.Stamp()}.csv"),
            "model", "set", "track", "room", "source", "method", "errors", "words", "wer", "segments", "segmentSeconds", "decodeSeconds", "text");
        foreach (var track in tracks)
        {
            foreach (var room in rooms)
            {
                var (audio, offset) = Load(track, room, source, Opdeling.Seed(set));
                foreach (var method in methods)
                {
                    string text;
                    int count;
                    double segmentSeconds;
                    double decode = 0;
                    if (method == "facit")
                    {
                        var parts = new List<string>();
                        var margin = Rate / 5;
                        foreach (var clip in track.Clips)
                        {
                            var piece = audio[Math.Clamp(clip.Start + offset - margin, 0, audio.Length)..Math.Clamp(clip.End + offset + margin, 0, audio.Length)];
                            var (t, seconds) = engine.Transcribe(Codec.Prepare(Codec.ToPcm(piece)));
                            decode += seconds;
                            if (t.Length > 0) parts.Add(t);
                        }

                        text = string.Join(' ', parts);
                        count = track.Clips.Count;
                        segmentSeconds = track.Clips.Sum(x => x.End - x.Start) / (double)Rate;
                    }
                    else
                    {
                        using var segmenter = Candidates.Create(method);
                        var run = Opdeling.Feed(segmenter, Opdeling.ToBytes(audio));
                        var parts = new List<string>();
                        foreach (var segment in run.Segments)
                        {
                            var samples = new short[segment.Pcm16.Length / 2];
                            Buffer.BlockCopy(segment.Pcm16, 0, samples, 0, samples.Length * 2);
                            var (t, seconds) = engine.Transcribe(Codec.Prepare(samples));
                            decode += seconds;
                            if (t.Length > 0) parts.Add(t);
                        }

                        text = string.Join(' ', parts);
                        count = run.Segments.Count;
                        segmentSeconds = run.Segments.Sum(x => (x.EndMs - x.StartMs) / 1000.0);
                    }

                    var wer = asr.Text.WordErrorRate.Compute(track.Reference, text);
                    var rate = (double)wer.Errors / wer.ReferenceWords;
                    Log.Line($"{model} {track.Name,-12} {room,-12} {source,-10} {method,-30} WER {rate,6:P1} ({wer.Errors}/{wer.ReferenceWords}) {count,3} ytringer, {segmentSeconds,5:0} s, afkodning {decode,5:0} s");
                    csv.Row(model, set, track.Name, room, source, method, wer.Errors, wer.ReferenceWords, rate, count, segmentSeconds, decode, text);
                }
            }
        }
    }

    /// <summary>Lyden i rummet og hvor mange samples den er forskudt i forhold til sporet (kun optagelser fra browseren har en forskydning).</summary>
    internal static (float[] Audio, int Offset) Load(Track track, string room, string source, int seed = 2026)
    {
        var direct = Scenarios.Hear(track, room, seed).Mix;
        if (source == "direkte")
        {
            return (direct, 0);
        }

        if (track.Name != "taet-1-20")
        {
            throw new ArgumentException("Optagelserne fra browseren findes kun til sporet taet-1-20 (step 30).");
        }

        var suffix = source == "browser-fra" ? "fra" : "til";
        var path = Path.Combine(Paths.Data, "browser", $"{room}-browser-støjdæmpning-{suffix}.wav");
        var capture = asr.Audio.Wav.Read(path);
        return (capture, Segmentation.Offset(direct, capture));
    }
}
