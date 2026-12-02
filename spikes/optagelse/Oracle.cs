namespace optagelse;

/// <summary>
/// Skiller to ting ad, som browser-målingen blander sammen: hvor støjet lyden er, og hvor godt den deles i ytringer. De samme støjede spor
/// (uden browseren) skrives ned på tre måder: (1) som api gør i dag (MeetingSegmenter), (2) med klippenes rigtige grænser (facit for en perfekt
/// opdeling) og (3) ved at give hele sporet til genkenderen, som deler det med Silero VAD. Kør:
/// oracle [model] [--clips 20] [--rooms ren,stoej,staerk-stoej,langt-vaek] [--threads 2]
/// </summary>
public static class Oracle
{
    private const int Rate = 16000;

    public static void Run(Args args)
    {
        var model = args.Positional.FirstOrDefault() ?? "whisper-turbo";
        var clipCount = args.Int("clips", 20);
        var rooms = (args.Option("rooms") ?? string.Join(',', Rooms.Names)).Split(',', StringSplitOptions.RemoveEmptyEntries);
        var clips = Clips.Load(clipCount);
        var reference = string.Join(' ', clips.Select(x => x.Reference));
        var cleanClips = clips.Select(x => asr.Audio.Wav.Read(x.Path)).ToList();
        var clean = Rooms.Concatenate(cleanClips, gapSeconds: 1.0, leadSeconds: 1.5, tailSeconds: 1.0);
        var truth = new List<(int Start, int End)>();
        var position = (int)(1.5 * Rate);
        foreach (var clip in cleanClips)
        {
            truth.Add((position, position + clip.Length));
            position += clip.Length + Rate;
        }

        using var engine = new Engine(model, args.Int("threads", 2));
        engine.Transcribe(clean[(Rate * 2)..(Rate * 10)]);
        using var csv = new CsvFile(Path.Combine(Paths.Results, $"oracle-{model}-{Log.Stamp()}.csv"), "model", "room", "method", "errors", "words", "wer", "text");
        foreach (var room in rooms)
        {
            var heard = Rooms.Apply(room, clean);

            var current = BrowserTest.TranscribeLive(engine, heard);

            var perfect = new List<string>();
            var margin = Rate / 5;
            foreach (var (start, end) in truth)
            {
                var piece = heard[Math.Max(0, start - margin)..Math.Min(heard.Length, end + margin)];
                if (engine.Transcribe(Codec.Prepare(Codec.ToPcm(piece))).Text is { Length: > 0 } text) perfect.Add(text);
            }

            var whole = engine.Transcribe(Codec.Prepare(Codec.ToPcm(heard))).Text;

            foreach (var (method, text) in new[] { ("api i dag (MeetingSegmenter)", current), ("perfekt opdeling (facit)", string.Join(' ', perfect)), ("Silero VAD på hele sporet", whole) })
            {
                var wer = asr.Text.WordErrorRate.Compute(reference, text);
                Log.Line($"{model} {room,-12} {method,-30} WER {(double)wer.Errors / wer.ReferenceWords,6:P1} ({wer.Errors}/{wer.ReferenceWords})");
                csv.Row(model, room, method, wer.Errors, wer.ReferenceWords, (double)wer.Errors / wer.ReferenceWords, text);
            }
        }
    }
}
