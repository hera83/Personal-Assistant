using System.Text.Json;
using api.Extensions;
using Concentus;
using Concentus.Enums;
using Concentus.Oggfile;

namespace optagelse;

/// <summary>
/// Kodek-målingen: hvert klip i hvert rum sendes gennem den vej, en mødeoptagelse går: PCM16 i 16 kHz, Ogg/Opus, afkodning (som
/// Transskribér igen) og talegenkenderen. Ukomprimeret lyd (WAV) er facit for, hvad kodekken koster. Kør:
/// codec [model] [--clips 40] [--variants wav,voip-24,...] [--rooms ren,stoej,langt-vaek] [--threads 2] [--tag t]
/// </summary>
public static class Codec
{
    public sealed record Variant(string Name, OpusApplication? Application, int Bitrate, int? Complexity = null);

    /// <summary>"voip-24" er det, api gør i dag (step 15). WAV er ukomprimeret.</summary>
    public static readonly Variant[] All =
    [
        new("wav", null, 0),
        new("voip-16", OpusApplication.OPUS_APPLICATION_VOIP, 16_000),
        new("voip-24", OpusApplication.OPUS_APPLICATION_VOIP, 24_000),
        new("voip-32", OpusApplication.OPUS_APPLICATION_VOIP, 32_000),
        new("voip-48", OpusApplication.OPUS_APPLICATION_VOIP, 48_000),
        new("voip-64", OpusApplication.OPUS_APPLICATION_VOIP, 64_000),
        new("audio-24", OpusApplication.OPUS_APPLICATION_AUDIO, 24_000),
        new("audio-32", OpusApplication.OPUS_APPLICATION_AUDIO, 32_000),
        new("audio-48", OpusApplication.OPUS_APPLICATION_AUDIO, 48_000),
        new("audio-64", OpusApplication.OPUS_APPLICATION_AUDIO, 64_000),
        new("audio-96", OpusApplication.OPUS_APPLICATION_AUDIO, 96_000),
        new("voip-24-k10", OpusApplication.OPUS_APPLICATION_VOIP, 24_000, 10)
    ];

    /// <summary>Samme kald som OggOpusRecorder (api/infrastructure/Meetings), men med tilstand og kompleksitet som parametre.</summary>
    public static byte[] Encode(short[] pcm, Variant variant)
    {
        var encoder = OpusCodecFactory.CreateEncoder(Rooms.SampleRate, 1, variant.Application!.Value);
        encoder.Bitrate = variant.Bitrate;
        if (variant.Complexity is { } complexity) encoder.Complexity = complexity;
        using var stream = new MemoryStream();
        var ogg = new OpusOggWriteStream(encoder, stream, null, Rooms.SampleRate);
        ogg.WriteSamples(pcm, 0, pcm.Length);
        ogg.Finish();
        return stream.ToArray();
    }

    /// <summary>Samme afkodning som OggOpusReader (Transskribér igen).</summary>
    public static short[] Decode(byte[] ogg)
    {
        var decoder = OpusCodecFactory.CreateDecoder(Rooms.SampleRate, 1);
        var reader = new OpusOggReadStream(decoder, new MemoryStream(ogg));
        var result = new List<short>();
        while (reader.HasNextPacket)
        {
            var packet = reader.DecodeNextPacket();
            if (packet is { Length: > 0 }) result.AddRange(packet);
        }

        return [.. result];
    }

    public static short[] ToPcm(float[] samples) => samples.Select(x => (short)Math.Clamp(Math.Round(x * 32767.0), -32768, 32767)).ToArray();

    /// <summary>Som api: lydstyrken jævnes ud i hver ytring, før den går til talegenkenderen.</summary>
    public static float[] Prepare(short[] pcm)
    {
        var bytes = new byte[pcm.Length * 2];
        Buffer.BlockCopy(pcm, 0, bytes, 0, bytes.Length);
        var normalized = PcmAudioHelper.Normalize(bytes);
        var result = new float[pcm.Length];
        for (var i = 0; i < result.Length; i++) result[i] = BitConverter.ToInt16(normalized, i * 2) / 32768f;
        return result;
    }

    public sealed record Row(string Room, string Variant, string Clip, int Errors, int Words, int Bytes, double Seconds, string Text);

    public static void Run(Args args)
    {
        var model = args.Positional.FirstOrDefault() ?? "parakeet-tdt-0.6b-v3-int8";
        var clipCount = args.Int("clips", 40);
        var variants = (args.Option("variants") ?? string.Join(',', All.Select(x => x.Name))).Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(name => All.FirstOrDefault(x => x.Name == name) ?? throw new ArgumentException($"Ukendt variant {name}.")).ToList();
        var rooms = (args.Option("rooms") ?? string.Join(',', Rooms.CodecNames)).Split(',', StringSplitOptions.RemoveEmptyEntries);
        var tag = args.Option("tag") is { Length: > 0 } t ? "-" + t : string.Empty;
        var stamp = Log.Stamp();

        var clips = Clips.Load(clipCount);
        Log.Line($"Indlæser {model} ...");
        using var engine = new Engine(model, args.Int("threads", 2));
        engine.Transcribe(Wav16(clips[0])); // koldt kald, tæller ikke med

        var rows = new List<Row>();
        using var csv = new CsvFile(Path.Combine(Paths.Results, $"codec-{model}{tag}-{stamp}.csv"),
            "model", "room", "variant", "clip", "errors", "words", "bytes", "seconds", "text");
        foreach (var room in rooms)
        {
            var cache = new Dictionary<string, float[]>();
            foreach (var variant in variants)
            {
                int errors = 0, words = 0;
                long bytes = 0;
                double seconds = 0;
                foreach (var clip in clips)
                {
                    if (!cache.TryGetValue(clip.Id, out var heard))
                    {
                        heard = Rooms.Apply(room, Wav16(clip), seed: int.TryParse(clip.Id, out var seed) ? seed : 7);
                        cache[clip.Id] = heard;
                    }

                    var pcm = ToPcm(heard);
                    var size = 0;
                    if (variant.Application is not null)
                    {
                        var ogg = Encode(pcm, variant);
                        size = ogg.Length;
                        pcm = Decode(ogg);
                    }

                    var (text, _) = engine.Transcribe(Prepare(pcm));
                    var wer = asr.Text.WordErrorRate.Compute(clip.Reference, text);
                    errors += wer.Errors;
                    words += wer.ReferenceWords;
                    bytes += size;
                    seconds += clip.Seconds;
                    rows.Add(new Row(room, variant.Name, clip.Id, wer.Errors, wer.ReferenceWords, size, clip.Seconds, text));
                    csv.Row(model, room, variant.Name, clip.Id, wer.Errors, wer.ReferenceWords, size, clip.Seconds, text);
                }

                var mbPerHour = bytes / seconds * 3600 / 1e6;
                Log.Line($"{model} {room,-10} {variant.Name,-12} WER {(double)errors / words,6:P1} ({errors}/{words})  {(variant.Application is null ? "lydfil: 115,2" : mbPerHour.ToString("0.0"))} MB/time");
            }
        }

        Summarize(model, rows, clips.Count, stamp, tag);
    }

    private static float[] Wav16(Clip clip) => asr.Audio.Wav.Read(clip.Path);

    /// <summary>Samlet WER pr. rum og variant og forskellen til WAV med et 95 %-konfidensinterval, regnet parvist over klippene.</summary>
    private static void Summarize(string model, List<Row> rows, int clipCount, string stamp, string tag)
    {
        var summary = new List<Dictionary<string, object?>>();
        foreach (var room in rows.Select(x => x.Room).Distinct())
        {
            var reference = rows.Where(x => x.Room == room && x.Variant == "wav").ToDictionary(x => x.Clip);
            foreach (var variant in rows.Where(x => x.Room == room).Select(x => x.Variant).Distinct())
            {
                var mine = rows.Where(x => x.Room == room && x.Variant == variant).ToList();
                var errors = mine.Sum(x => x.Errors);
                var words = mine.Sum(x => x.Words);
                var entry = new Dictionary<string, object?>
                {
                    ["room"] = room, ["variant"] = variant, ["clips"] = mine.Count, ["words"] = words, ["errors"] = errors,
                    ["wer"] = Math.Round((double)errors / words * 100, 2),
                    ["mbPerHour"] = variant == "wav" ? 115.2 : Math.Round(mine.Sum(x => x.Bytes) / mine.Sum(x => x.Seconds) * 3600 / 1e6, 1)
                };
                if (reference.Count > 0 && variant != "wav")
                {
                    var diffs = mine.Select(x => (double)(x.Errors - reference[x.Clip].Errors)).ToList();
                    var mean = diffs.Average();
                    var sd = Math.Sqrt(diffs.Sum(d => (d - mean) * (d - mean)) / Math.Max(1, diffs.Count - 1));
                    entry["deltaPp"] = Math.Round(diffs.Sum() / words * 100, 2);
                    entry["ci95Pp"] = Math.Round(1.96 * sd * Math.Sqrt(diffs.Count) / words * 100, 2);
                }

                summary.Add(entry);
            }
        }

        var path = Path.Combine(Paths.Results, $"codec-{model}{tag}-{stamp}.json");
        File.WriteAllText(path, JsonSerializer.Serialize(new { model, clips = clipCount, summary }, Log.Json));
        Log.Line($"Skrevet: {path}");
        foreach (var entry in summary)
        {
            Log.Line($"  {entry["room"],-10} {entry["variant"],-12} WER {entry["wer"],6} %  Δ {(entry.TryGetValue("deltaPp", out var d) ? d : "-"),6} ± {(entry.TryGetValue("ci95Pp", out var c) ? c : "-"),-5}  {entry["mbPerHour"]} MB/time");
        }
    }
}
